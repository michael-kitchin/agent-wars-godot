# Execution Plan: Ready's Planning Clock, Wider Attack Lines, the Command Tab on Resume, Terrain Levels, the AW Icon, Hovering Pieces and Build Panels, the Opening Window, Rounded Panels and Hairlines

This plan builds the nine items of [2026-12-26-feature-ux-updates-1-build-feature-changes.md](2026-12-26-feature-ux-updates-1-build-feature-changes.md), "the list", including the token changes that [2026-12-26-strategic-map-hovering-pieces-visual-spec.md](2026-12-26-strategic-map-hovering-pieces-visual-spec.md) ("the spec") describes, with its media folder `2026-12-26-strategic-map-hovering-pieces-media/`.

Read the decisions log first: [2026-12-26-feature-ux-updates-1-decisions.md](2026-12-26-feature-ux-updates-1-decisions.md). Its **User** rows bind you, and so do the owner's answers written in the list. The **Agent** rows are the planner's calls, and the phases follow them. When you make a call of your own, add a row as your run's prompt says.

**Never stage** the list, the spec or anything in its media folder. Only the run that opens the pull request archives them (see the end of this plan). Copying the six symbol files into `AgentWars.Godot/Assets/Units/` (Phase 9) is allowed: those copies are the port's assets.

Each phase ends at a state that builds, passes its targeted tests, updates its documents and can be committed on its own. Commit only when your run's prompt allows it (rule 11).

| Phase | What it delivers | Needs |
|---|---|---|
| 1 | Ready's clock counts the commanders' own planning time | None |
| 2 | Ranged, air strike and missile lines 25% wider | None |
| 3 | A hosted load starts with planning off (proved first) | None |
| 4 | The console opens on Command when a saved match resumes | 3 |
| 5 | The program's AW icon | None |
| 6 | The window first appears at its starting size | None |
| 7 | One 6 px radius for every panel | None |
| 8 | The minimap's rounded frame, buttons, layer popup and legend gaps | 7 |
| 9 | The new unit symbols, printed flat: the raised symbols and their switch go | None |
| 10 | The geometry of pieces and build panels, in Presentation | None |
| 11 | Pieces replace coins: layers, top face, tabs, stalk, lift, facing and picking | 9, 10 |
| 12 | The pieces' ground shadow, selection, hover, fades, flights, wrecks and samples; the old coin code goes | 11 |
| 13 | The build panel model, in Presentation | 10 |
| 14 | Build panels in the world, their presses, names and glyphs | 12, 13 |
| 15 | The rule for terrain levels and each kind's steps, in Presentation | 10 |
| 16 | Terrain levels on the world map and in battles, denser rubble | 15 |
| 17 | The edge data of the terrain models, in Presentation | 16 |
| 18 | Hairlines on the terrain models | 17 |
| 19 | The documentation pictures and a last pass over the documents | 1 to 18 |

Phase 4 needs Phase 3 because a hosted load must start with planning off before the Command tab opens to show Start. Phases 11 and 12 replace the coins in two steps, so each can be reviewed. Phase 14 needs the pieces of Phase 12, because a press on a panel must check for a nearer piece. Phases 15 and 16 need the lift constant from Phase 10. Phase 17 follows Phase 16 because the rubble mesh changes there. The documentation pictures change in almost every visual phase, so they are taken once, in Phase 19 (decisions log).

## Before You Start

### Read These

1. `AGENTS.md` and every rule in `.cursor/rules/`. These matter most here:
   - **01, 04:** orienting comments. Every new type and member gets Purpose, When to use, Expected outcome and Exceptions, as the code around it does. Shader files open with the three-line header (what it draws, why it exists, what to expect).
   - **06:** one copy of shared code. One radius constant for panels, one piece geometry type, one level rule shared by hints and blocks.
   - **09:** a source file should stay at or under 600 lines and must never pass 1000. Count before you edit. Files near or at 600 now: `CameraRig.cs` (600), `JoinFlow.cs` (599), `BattleHost.cs` (599), `PlayedMatch.cs` (598), `GameClient.cs` (597), `BuildHost.cs` (596), `TerrainView.cs` (594), `CoinStack.cs` (594), `MatchMap.cs` (593), `MapInput.cs` (585), `ConsoleFrame.cs` (583), `MatchChrome.cs` (560), `UnitLayer.cs` (556), `InspectionLayer.cs` (536). Add no net lines to them. Move code into new small types.
   - **10:** at most 6 parameters. A positional record's parameters count.
   - **11:** no commits unless your run's prompt allows them.
   - **12:** no plan labels (phase numbers, run numbers, decision numbers) in code, `doc/`, the decisions log or commit messages.
   - **13, 14** and `doc/naming-conventions.md`, **16** for Markdown, **17** for Godot C#.
2. The design rules in `doc/architecture-v1.md`. The Godot project holds no rules. Every number and decision that can live in `AgentWars.Presentation` lives there, with tests.
3. `doc/ux-specification.md`, The Interface Matches the Reference. Read the reference at tag `v3.10.3` only, with `git -C ../agent-wars-public show v3.10.3:<path>`, and never edit it.
4. The whole spec. Open every picture in its media folder before you start Phases 9 to 14. The text wins over a picture.
5. The element documents that each phase names. Each phase updates the documents it makes wrong, in the same change.

### What the Planner Found

These are the facts the planner checked. Check each one again before you build on it.

**Corrections to the list's notes**

- **Place names don't read the minimap's `ObstacleRight`.** Only the chat panel (`MatchChat.cs` into `ChatPanel.Place`) and the message window (`MatchMessages.cs` into `MessageWindow.Place`) read it. Place names get reserved boxes from `InspectionLayer` and the build marker layer (`BoxesChanged`), and `MatchWaiting.cs` reads the minimap's right edge directly for the banner strip.
- **Observing selects the Command tab but leaves the console folded.** `ConsoleState.Observing` moves Orders, Build or Forces to Command and keeps the console folded (`CommandersModelTests.TheConsoleMovesToCommandWhileObserving`). `opponent-tab-commander.md` lines 13 and 62 say the console "opens on" it, which overstates it. Fix those lines in Phase 4.
- **Dunes have no dark sides today.** `hint.gdshader` classes a face as a side by `1 - smoothstep(0.45, 0.65, abs(NORMAL.y))`, and dune faces have a normal y of about 0.9, so they read as tops. The rock's upper faces read as tops too. Phase 18 keeps that rule for the faces and draws lines on every real edge.

**The piece's size.** Every map and every battle is scaled so a hex is 10 world units across, corner to corner (`MapScale.CellSpanUnits`, H3's mean width, which is twice the mean edge). So E is 5 and R = 0.4 × E = 2.0, which is today's coin as drawn (`TokenStem.DrawnRadius = 2.0`). The 1.6 in `TokenPlacement.Radius` is the coin before the stack's scale of 1.25. The owner chose R = 2.0 on every map and in battles, with a lift of 1.6 R = 3.2 units above the ground at the hex center (decisions log). On the global map's Miller projection, hexes far from the equator are drawn larger. The pieces still use R = 2.0.

**Phase 1: the Ready clock.**
- `ReadyState.Of` (`AgentWars.Presentation/Panels/ReadyState.cs`) shows `AiThinking` with `AiWait(input.AiWaitSeconds, planning.Length)`.
  - The count is every not-ready seat that `PlansItself`, which is true for every AI seat (`SeatReadiness.PlansItself => Kind == Ai || IsStandIn`), built-in and standing-orders seats included.
  - The format `AI: {mm}:{ss} (x{n})` already matches the reference's `formatElapsedMmSs`: minutes are padded to two digits and never capped.
- `ReadyControl` (`AgentWars.Godot/Play/ReadyControl.cs`) counts `_waited` from `Restart()`.
  - `Restart()` is called from `MatchChrome.Update` on every view. Every order edit sends the editor a new view, so the clock goes back to 00:00 on each order.
  - `MatchChrome.Redraw` passes the same number to `TopBarModel.Create` for the seat chips' "Thinking m:ss".
- The host already tracks each commander's start (`CommanderStatusBoard`, `CommanderStatus.PlanningSince`). Only model-led seats with planning on are ever in `CommanderState.Planning`.
- The host sends `CommanderStatusRow.PlanningMilliseconds` while a seat plans. The client keeps it as `PlanningSince`:
  - joined clients through `CommanderStatusAdapter`;
  - in-process matches through `MatchCommanders.Reported`.
  - `MatchCommanders.Cards` holds `CommanderCard.Phase` and `PlanningSince`.
- **A gap:** `MatchCommanders.OnView` makes cards only for seats whose `SeatSummary.Kind` is Ai. A stand-in seat shows as Human, so its report stays in `CommandersModel.Waiting` and never becomes a card.
- **The reference** (`openRouterUiHelpers.ts`, `commanderPoolClient.ts`) shows "AI: MM:SS (xN)" only while some commander row has the status 'planning'.
  - MM:SS is the longest `planningElapsedMs` of those rows, and N is their count. Otherwise the button reads "Ready".
  - During playback the button shows playback, so a model that finishes during playback never shows the clock. That stays.
- `MatchReadiness` and `ReadyControl` have no tests. `ReadyStateTests` and `ReadyStateSeveralHumansTests` cover `ReadyState`.

**Phase 2: attack lines.**
- `OrderLineLook` (`AgentWars.Godot/Terrain/OrderLineLook.cs`) holds `CoreHalfWidth = 0.225`, `CasingHalfWidth = 0.4`, private `ArrowLength = 1.65` and `ArrowHalfWidth = 0.9`.
  - `Arrow(RoutePart)` has fixed sizes.
  - The widths go in at `OrderLayer.cs` lines 175 to 181 and `PlaybackLayer.cs` lines 207 to 212, through `RibbonMeshes.Ribbon(points, halfWidth)` and `RibbonMeshes.Arrow(points, length, halfWidth)`.
- **The planning kinds** are in `OrderLineStyle`: `MovementSolid`, `MovementDashed`, `AttackSolid` (ranged), `AttackDashed` (air strike or air drop) and `AttackDotted` (missile). `OrderLayer.IsAttack(style)` exists.
- **The reach outline** is drawn with `AttackDashed` at `ReachAlpha` (`OrderLayer.cs` line 141), so keying the width on `IsAttack` would widen it too. The planner's call keeps its width.
- **The playback kinds** are in `PlaybackLineKind`: `Launch`, `Outbound`, `Return` and `Shot`. The planner's call widens all four, `Return` included, because it is part of an air strike's playback.
- `FlightArc` only lifts points. Arcs use the same widths.
- The battle map builds the same `OrderLayer` and `PlaybackLayer` (`BattleMap.cs` lines 316 and 322).
- `SightLayer` and `RouteLayer` have widths of their own and stay as they are.
- `doc/ux/map-overlays.md` has the width table at lines 35 to 41 and the width deviation at line 83. That deviation measures against a coin of radius 1.6, where the drawn coin has radius 2.0. Fix that too.

**Phases 3 and 4: loads and the Command tab.**
- **A solo load** starts with planning off: `SavedMatchStarter.RunAsync` passes `LocalMatchLoad(..., false)`, which becomes `LocalSessions.CommanderOptionsOf` (`PlanningOn = request.AutoStartAi`).
- **A hosted load** looks as if it starts with planning on. `HostedMatchPlan.ForLoaded` (`AgentWars.Host/Hosting/HostedMatchPlan.cs`, about lines 96 to 100) never sets `AutoStartAi`, which defaults to true, and `MatchBuilder.Session` copies it. That was read in the code and not run.
- `ConsoleState.Start` is folded on Orders. `ConsoleFrame.Open(tab)` unfolds on a tab through `Click`.
- Every live match, new or loaded, solo, hosted or a guest's, is built in `MatchLaunch.Build` into `new PlayedMatch`, through `GameClient.ShowMatch`.
- **How the client knows a match was loaded:**
  - A solo load knows through `SoloLoadFlow.Links().LoadedName`.
  - A hosted lobby knows through `LobbyStateUpdate.Loaded`, which becomes `LobbyInput.Loaded`, but that is not carried into `Started`.
  - `Started.Seeds` is set for every hosted match, so it is not a signal.
- A finished saved match also comes through `PlayedMatch`: `view.View.Result` is not null. Recordings go through `ReplayScreen` and not `PlayedMatch`.
- **The reference** (`consoleTabState.ts`, `consoleTabIdForLiveMatchLaunch`) opens Commanders unfolded only when the renderer loads onto a live match, which is a reopened or loaded match. A fresh new match collapses the console, and a finished match is left alone.

**Phase 5: the icon.**
- The reference's `build/icon.ico` is one 256 by 256 RGBA PNG inside an ICO: #FFD740 letters on a #14141C square, the same colors as `SplashModel`.
- `project.godot` has no `config/icon` or `config/windows_native_icon`, and `export_presets.cfg` names no icon.
- The Godot 4.7.2 program holds no "rcedit" string, so the Windows export edits its own resources. The release checklist needs no rcedit step.
- Pillow 11.3 is installed and pinned in `tools/pipeline-constraints.txt`.
- The notices check doesn't scan `Assets`.
  - `EveryDatasetHasACreditInTheAboutTab` counts the first seven `Credits` by position, so never insert a row before the eighth.
  - The planner's call adds no notices row for the icon or the symbols, because both are the owner's own MIT work.

**Phase 6: the window.**
- `Main._Ready` calls `PlaceWindow`, then builds the screen, then `ApplySavedMode`. When the window was resized, it waits one `FramePostDraw`.
  - `PlaceWindow` skips headless runs, fixed-size runs (`screenshot=`, `measure=`, `buildtime=`), a window that is not Windowed, and a size that is not the project's standard one, which is how an engine `--resolution` shows.
- Godot 4.7.2 has no setting that starts the main window hidden. It has `display/window/size/initial_position_type` and `initial_position`.
- The splash work found that a minimized or headless window draws no frame, so `StartCurtain` falls back after 10 process frames. Don't start minimized.
- `81c0e6ed` already set the clear color and the one-frame wait. It rejected an `override.cfg`.
- `DocShotDirector.PrepareWindow` and `MapMeasurement` place their own borderless windows at (0, 0).

**Phases 7 and 8: corners and the minimap.**
- `ChromeTheme.PanelBox(int radius, ...)` is called with 2, 3, 4 or 6:
  - `ChartsDialog` 4, `BannerStrip` 6, `BuildPopupParts.Frame` 2, `ChatPanel` 6, `DropDialog` 6, `GameMenu` 3, `LegendPanel` 2, `LobbyFrame` 6;
  - `MapToast` 2, `MessageWindow` 2, `ModalDialog` 4 (every modal, `BattleListDialog` included), `NetworkFrame.PanelBox` 6;
  - `NetworkResultStrip` 6, `PopoverChrome.Frame` 6, `ProblemNotice` 4, `SettingsDialog` 6, `StackCallout` 2, `ReplayPanel` 6, `ReplayResultPanel` 4.
- Hand-built panel boxes: `TooltipLayer.cs` line 74 (2 px) and `ChartTooltip.cs` lines 32 to 34 (3 px).
- `ChromeTheme.Build` sets 6 px for `PanelContainer` and 2 px for `PopupMenu`.
- `SelectionPanel.PanelBox` builds its own 6 px box. There is no shared constant. `AgentWars.Presentation/Style/ChromeMetrics.cs` holds the chrome's numbers, with `ChromeMetricsTests`.
- **Content that reaches the edge:**
  - `GameMenu` has 4 px top and bottom margins, 0 px at the sides, and square full-width row hovers.
  - `ChatPanel` has 0 px margins.
  - `LobbyFrame` clips its content with a square `_clip`.
  - `SelectionPanel.FlatEnd` end buttons have square hover fills.
- **Docked bars stay square:** the top bar, the console's panel, header, footer and rail, `NewGameBar`, the network top and footer bars, and `NetworkLobbyFold.Drawer`.
- **`MinimapPanel`** (439 lines) draws its frame in `_Draw` with `DrawRect` (Panel fill, 1 px Border) and sets `ClipContents`.
  - `_toggle` sits at (1, 1). `_tabsToggle` sits at (1, `PanelHeight` − 33), which is the bottom of the picture, not of the panel, when the row shows. Both use the theme's teal button boxes.
  - Collapsed, the panel is 34 by 34 and holds only `_toggle`.
  - `MinimapTabRow` is a child at `(0, PanelHeight)`, `RowHeight = 59`, with a hard-coded width of 280.
  - The class summary says "lower right", but the panel sits at the top left. Fix the comment.
- **`LegendPanel`** is `TopLevel`. `LegendPlacement` has `Gap = 8` and `Inset = 12`.
  - `MinimapTabsTests.TheLegendOpensBesideThePanelOrUnderItOnANarrowMap` asserts the 8 px.
  - `PlaceLegend` passes `Position.Y + Size.Y`, and `Size.Y` includes the row.
- `doc/ui-style-guide.md` line 27 is the corner rule that changes.

**Phase 9: the symbols.**
- The six replacement files use `viewBox="-2 -2 52 52"` and end with a C2PA `<metadata>` block of about 7 KB of base64 ("Claude provided this file at the request of a user").
- The current `armor.svg` already uses that viewBox, and `mixed.svg` uses `0 0 40 40`. `CoinStack` scales the mixed symbol by `MixedShare = 0.5 * 4/3` on the flat picture and on the relief.
- The imports use `svg/scale=6.0`.
- The symbols are loaded by name in five places:
  - `UnitCoinKit.SymbolOf`, `LobbyForces`, `ReportBody` and `SelectionDetails`, through `UnitCoinKit.NameOf`;
  - `DiceChipLayer.PictureOf`.
  - `TipPictures` and the new-game screen also show them. Find their loads.
- `UnitSymbols` and `SymbolSvgReader` in Presentation read the asset files for the raised symbols. `ChamferedLetters`, the splash, uses only `SymbolOutline` and `SymbolRegion`, so those two stay.
- **`SymbolSvgReader` cannot read the new files.** It accepts only `path` and `rect` elements right under the root, and the new files use `<g>`, `<metadata>`, `<circle>` and `<polygon>`. Copying them while the raised symbols exist breaks the symbol tests and logs an error at every match start, so the raised symbols go first (Phase 9). Godot's own importer draws the flat pictures and is not affected.
- `AgentWars.Presentation.csproj` embeds `AgentWars.Godot/Assets/Units/*.svg` for that reader, and `SymbolRegionTests` reads the six files through `UnitSymbols`.
- The history scan's built-in content kinds find nothing in the media folder, the C2PA blocks included (checked December 26).

**Phases 10 to 14: coins today.**
- **The coin types:**
  - `CoinStack` (594 lines) is one stack: up to two offset coins, a body, rim and edge each, a stem, a foot, a flat `Symbol` quad, a raised `Relief`, a `Label3D` count badge, a `Label3D` `¤` and a gold ground `Ring`. It is scaled by 1.25.
  - `UnitCoinKit` (512) holds the shared meshes and unshaded materials.
  - `CoinLooks` turns piles and last-seen groups into `CoinLook`:
    - a mixed-owner pile is `#B0B0B0` with a `#222222` glyph;
    - Neutral uses `SeatPalettes.Of(owner).Map` and `.Text` (`#141414`, `#D9D9D9`);
    - mirroring comes from `board.IsMirrored`.
- **`UnitLayer`** (556):
  - It pools stacks, places them at `TokenPlacement.UndersideHeight` (6.6 over the highest ground within 1.6), and turns them each frame with `Face`.
  - It moves flyers on `FlightArc` heights, and fades movers in steps (`FadeStep`).
  - `PickCoin(ray)` tests the distance from a ray to a point 0.8 above the root, against `PickRadius = 3.2`.
  - `ShowSelection` lifts selected stacks through `StackLifts`. `SelectionPulse` pulses the ring, and `HoverOutlines` shows the hover ring.
- **Other users:** `TokenLayer` (map-proof sample coins, no stem, `SampleHover` 1.7), `WreckLayer` (lost coins that fall, no stem), `UnitWarmUp`, `TokenDocShots`, `CoinMask` (the `CoinNodes` group) and `BattleMap`, which builds its own `UnitLayer`.
- **Readers of the coin's height or size:**
  - `MapScreenPoints` (`TokenStem.MiddleHeight` and `DrawnRadius`: the anchor of the stack callout and the chips);
  - `CombatMarks` (underside + 4), `SightLayer` (`coin_radius`), `WreckLayer`;
  - `CoinBadgeSize` (pixels of a coin), `HintPlacement` and `UrbanSpots` (the free circle `Radius + 0.3`).
- **The effect switches** `LookEffect.Rims` and `Symbols` are used by `CoinStack`, `SymbolBand`, `UnitCoinKit`, `EffectRows` and `MapLaunchOptionsTests`.
  - `EffectSet` stores bits by enum ordinal in memory. Saved settings and `effects-off=` use the names, and an unknown name is ignored and logged, so removing the two values is safe for stored files.
- **Coin materials** are unshaded and drawn in the transparent pass with a depth pre-pass at `MapDrawOrder.CoinBodies`, because place names are drawn with no depth test and must lie under the coins.
- **Build markers:**
  - `BuildMarkers.Of` gives `BuildMarker(Cell, Text, Tip, Selected, Crowded, IsHire)` for held build hexes and hire hexes.
  - `BuildMarkerFeed` hides them all unless `BuildMarkers.ZoomShown` (half the opening distance) and while dice chips show.
  - `BuildMarkerLayer` (293) draws each as a `BuildMarkerButton` over the map. It moves crowded or `Lowered` markers down by `BandShare` of a hex, cuts coins out with `CoinMask`, and sends place-name boxes (`BoxesChanged`).
  - `BuildHost` uses `HoldsPoint` for `KeepsOpenAt`. A press gives `(cell, shift)`.
  - Today's look: teal face (`ButtonFace`) with a `ButtonBorder` edge, a selected marker `#1D8A82` with a white edge, a hire marker with an inverted light face and teal text.
- **Production labels:** `HexOverlays.Of` gives each hex's `ProductionLabel(Text, Bold, Lowered)`.
  - `InspectionLayer.Place` draws the sign (`ProductionLabels.Sign`, white) and the number as screen-sized labels.
  - Held hexes that show a marker are dropped through `SetCoveredLabels`.
  - The text starts with the sign `⚒︎`. The production icon is white on every label and build marker, and teal on a hire marker (the planner's call turns that cream on a panel).
- `BattleEntry.Process` also uses `BuildMarkers.ZoomShown` for the battle-entry markers. That stays.
- **Infrastructure glyphs** come from `InfraGlyphs.Layout(span, airport, seaport, close)`. It returns `GlyphPlace(Kind, Right, Up, Size)` in world x and −z, above the hex center.
- The camera tilts 55 degrees (`CameraPose.TiltDegrees`), close to the mockup's 52.
- The renderer is Forward Plus, so `Decal` works. No decal is used yet.

**Phases 15 to 18: terrain models.**
- **`HintKinds`:**
  - `For` gives forest 40 trees, desert 6 dunes and 5 rocks, plains 30 grass tufts, arctic 10 ice floes and wetlands 24 reeds.
  - `SizeOf` gives (low, high) sizes, `HeightShare` gives dune 0.075, rock 0.6, floe 0.24 and 1 for the rest, and `ShadesSides` gives Dune, Rock, IceFloe, Block and Rubble.
  - `BlockWidth = 0.28`, `RubbleHeightShare = 0.3`, `BattleBlockScale ≈ 4.2857`.
- **Tallest today:** trees 0.65, blocks 0.5, and battle blocks about 2.14.
- **`HintPlacement.Place(surface, cell, coin, kind, count)`** hashes points per hex. Trees use `cell.ToString()` and keep legacy positions. `HintKindsTests` and `HintPlacementTests.TreesStayWhereTheyWere` pin sizes and tree positions.
- **`HintSpot(Point, Yaw, Scale, Shade)`** has no level.
- **`HintLayer`** builds one `MultiMesh` for each terrain column, row and kind:
  - Transform3D with colors and no custom data.
  - `Place` scales Block and Rubble as `(blockWidth, spot.Scale, blockWidth)` and the others uniformly.
- **Hint cells:**
  - The world map's hint cells are strategic hexes (`MapLoader.cs` line 78).
  - A battle's hint cells are tactical cells (`BattleLoader.cs` lines 41 and 61), each 10 units wide like a strategic hex.
- **`UrbanSpots.Prepare(map, surface)`** runs once, from start data, on the loading worker:
  - Each urban hex lists its tactical children that are urban and not airports or seaports, with a spot or null.
  - `Standing(hex, lost)` and `Fallen(hex, lost)` split them by the count of lost cells. The lost cells are the first ones in cell order: a match counts lost cells per hex and doesn't name them.
  - Each block and heap stands at its own tactical cell's place (`HintPlacement.ForCell`), so the urban and rubble cells show where they are within the strategic hex. That is the owner's premise. So levels counted on tactical cells across hex borders show heights varying inside a city.
- **A battle** uses `BattleGround.UrbanSpots` and `RubbleSpots` from `BattleCellView`, and each cell becomes `BattleCityCluster.Of(spot, scale)`: six blocks on rings of 1.9 and 2.7, with heights from 0.5 to 1.0.
- **Neighbors:** `HexGrid.Disk(cell, 1)` in Core gives the cell and its neighbors. Filter the cell out by value, and remember that a pentagon has five neighbors. Only `AgentWars.Core/Geometry` may use the H3 library (`GeometryLibraryTests`).
- **The hint meshes** (`HintMeshes.Of`) are non-indexed, with flat normals and only Vertex and Normal arrays:
  - Block: a box without a bottom, 10 triangles.
  - Rubble: five slabs, 60 triangles.
  - Rock: 12 triangles.
  - Dune: 6 triangles.
  - Floe: 18 triangles.
  - UV, UV2 and CUSTOM0 to CUSTOM3 are free, and so is the multimesh's custom data. COLOR is the instance color.
- **`hint.gdshader`** (29 lines) darkens sides by `side_shade` 0.5 and adds the haze. A shell outline pass (`hint_edge.gdshader`) was tried and deleted (`505e0d68`), because it read as an offset shadow.
- **Measuring:** `measure=<file>` measures the wide, middle, close and closest views at 1,920 by 1,080. `python -m tools.measure_busy_map` fails a view with a frame over 100 ms. `doc/architecture-v1.md` holds the target and earlier tables.

### Commands

Run these from the repository root in PowerShell:

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
Remove-Item Env:AGENT_WARS_OPENROUTER_KEY -ErrorAction SilentlyContinue
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~<name>"
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~<name>"
dotnet test AgentWars.Guardrails.Tests
python tools/check_scene.py
```

- **Build.** `dotnet build` builds the whole solution, the Godot project included, and must end with no warnings. Confirm that it succeeded before you trust a test command.
- **A locked test program.** If a build fails to copy a test program (MSB3021), build and test with `-p:BaseOutputPath=bin/alt/`. Leave the process that holds the lock alone.
- **Targeted tests only.** Each phase names its tests. Run no full suite, no `TwoProcess` test, no baseline and no smoke test. The final review stage runs everything.
- **Guardrails.** Run `dotnet test AgentWars.Guardrails.Tests` in every phase that adds or removes a file. It checks names, comments, uid files, line endings and notices.
- **The scene check.** Run `python tools/check_scene.py` in every phase that changes `AgentWars.Godot`. It sets scratch user folders by itself.
- **A new `.cs` under `AgentWars.Godot`** needs its `.cs.uid`:
  1. Build.
  2. Run `& $env:GODOT_PATH --headless --path AgentWars.Godot --import` with `APPDATA` and `LOCALAPPDATA` set to new folders under your scratch folder.
  3. Keep the new `.cs.uid`.
  4. Undo Godot's other rewrites with `git checkout -- AgentWars.Godot/Assets`, but not the `.import` files of assets you changed on purpose.
- **Deleting a `.cs` file** deletes its `.cs.uid` too.
- **Known failures.** Tests that already fail on main are listed in `.spec/known-test-failures.md`.
- **Line endings.** Keep each file's line endings. No tracked text file may have CR.
- **Scratch folders.** Every client run sets `APPDATA` and `LOCALAPPDATA` to a new pair of folders under your scratch folder and passes `matches=<scratch>`.
  - Never use the owner's profile, match files, a model or a key.
  - Never use the godot-run or godot-scene MCP servers.
  - Stop only the programs you started, by their ID, and wait for each to end before you report.

### How to Test Godot Code

Godot types can't be unit tested here. Put every number and decision in a Presentation type (a mesh, an offset, a placement, a width, a level, a state) and test that. The Godot class only applies what the Presentation type says.

### Pictures and Measurements

- **Which runs are allowed.** The pictures and measurements a phase names are the checks its item asks for, not smoke tests. Take no other client run in an implementation phase.
- **Where they go.** Save pictures into your scratch folder, never into `doc/media`, except in Phase 19.
- **How many.** Take a "before" picture once and an "after" picture once for each round of fixes. Report a failed run with its output, and don't retry it in a loop.
- **The size.** Pass it before `--`:

```powershell
$env:APPDATA = "$SCRATCH\appdata-1"; $env:LOCALAPPDATA = "$SCRATCH\local-1"
& $env:GODOT_PATH --resolution 1920x1080 --path AgentWars.Godot -- match=western_europe sides=3 seed=1 battles=off view=close matches=$SCRATCH\matches screenshot=$SCRATCH\pieces-after.png
```

- **Frame times:** `measure=$SCRATCH\m.json` with `match=global sides=6 seed=1` and with `match=western_europe sides=4 seed=1`, and `python -m tools.measure_busy_map`. Write the four views' `p99_ms` and `worst_ms` before and after into your run's report.

### Do Not Touch

- The rules of the game and the match file format. Only Phase 3 changes the host, and only the planning switch of a hosted load.
- Terrain, hex borders, infrastructure icons (apart from the glyph move of Phase 14), weather and tech icons, and place names' look.
- Order lines, range outlines, combat marks, dice chips, battle-entry markers and the stack callout: don't restyle them. Where one reads the coin's height or size to anchor itself, point it at the piece's (the planner's call). List any collision in your report.
- The splash screen's 3D logo, the reference clone, `reference/`, `F:\Data`, and the owner's Documents folder.

---

## Phase 1: Ready's Clock Counts the Commanders' Own Planning Time

While a commander plans, Ready reads "AI: MM:SS (xN)". MM:SS is the longest current planning time of the commanders whose state is Planning, and N is their count, stand-ins included. Otherwise Ready behaves as it does now, without that label.

### Presentation

1. Add `AgentWars.Presentation/Panels/PlanningClock.cs`:
   - `public readonly record struct PlanningClock(int Count, int LongestSeconds)`, with `None`.
   - `public static PlanningClock Of(IEnumerable<DateTimeOffset?> planningSince, DateTimeOffset now)`. It counts the non-null starts and takes the whole seconds of the longest elapsed time, never below 0.
   - Rows that aren't Planning pass null: decide the input type (a sequence of `(CommanderPhase, DateTimeOffset?)` is fine) and document it.
2. In `ReadyInput`, replace `AiWaitSeconds` with `PlanningClock Planning` (default `None`). Fix the property's doc comment.
3. In `ReadyState.Of`, the AI wait shows only when `input.Planning.Count > 0`:
   - **Observer:** `AiThinking` with `AiWait(LongestSeconds, Count)` while `Count > 0`, otherwise `NextTurn`, as today.
   - **Seated, not ready:** `AiThinking` while `Count > 0`. Otherwise go on to the Ready branch. A built-in or standing-orders seat that has not yet committed no longer holds Ready on "AI: 00:00".
   - **Seated, ready:** the second line reads `AiWait` only when every remaining seat plans itself and `Count > 0`. Otherwise it reads "Waiting on N", as today.
   - Fix the stale "m:ss" in `AiWait`'s doc comment.
4. `BattleReady` keeps its own `AiWaitSeconds`. Change nothing there.

### Godot

1. Keep each seat's planning start where a new view cannot lose it.
   - `CommandersModel.Seated` clears `Waiting` on every view, and a stand-in's report lives only there, so reading the cards and `Waiting` would drop a stand-in's clock at the next order edit.
   - Keep a dictionary of planning starts by seat in `CommandersModel`: every `Report` sets or removes its seat's entry (a start only while the phase is Planning), and `Seated` leaves it alone. Both news paths go through `Report`. Test that a stand-in's start survives `Seated`.
2. `MatchCommanders` gives the start of a seat, for example `DateTimeOffset? PlanningSince(SeatId seat)`. Build the `PlanningClock` from the readiness: only seats that `PlansItself`, are not ready and are not knocked out count. This also drops a stale entry when a player takes a stand-in seat back, whose row the host no longer sends.
3. Let `MatchChrome` ask for it. Hand it the lookup from `PlayedMatch`, which owns both, and pass the clock into `MatchReadiness.StateOf` in place of the wait seconds. `PlayedMatch.cs` is at 598 lines, so wire it with no net growth.
4. Keep `ReadyControl`'s once-a-second redraw: `SecondChanged` is driven by `_waited`, so `_waited` stays as the tick and no longer feeds the label. Also redraw Ready at once when the set of planning seats changes, so the button does not stay disabled, or enabled, for up to a second.
5. The seat chips' "Thinking m:ss" (`TopBarModel`) shows each seat's own planning time, not the shared number. Change how `TopBarModel.Create` receives it with the least change: a lookup by seat is fine. While a commander plans, the once-a-second tick also redraws the bar, so the chips count with Ready.
6. Fix `MatchReadiness.StateOf`'s doc comment.
7. **The chime must not play twice.** Ready can now be enabled between a view and the start of a consultation, so `ReadyChime` would chime then, and again when planning ends. Give `ReadyChime.OnReady` a flag that says an active seat that plans itself has not committed yet. While it is set, the chime neither plays nor takes the state as usable, so it plays once, when every such seat has committed, as today. A battle's Ready passes false. Add tests to `ReadyChimeTests`: Resolving, Ready with the flag, the AI wait, Ready without it gives one chime; a match with no AI seat chimes as before.

### Tests

- Add `PlanningClockTests`: none planning, two planning with the longer one winning, a start in the future reads 0, and whole seconds are truncated.
- In `ReadyStateTests` and `ReadyStateSeveralHumansTests`:
  - update the inputs to `Planning`;
  - add a test where an AI seat hasn't committed but no commander plans, and Ready reads "Ready" and is enabled;
  - add a test where a stand-in plans, and the label shows it.
- Fix every other test that sets `AiWaitSeconds`: `FoldedReadyTests`, `ReadyChimeTests`, `PanelModelTests`, `GameMenuAndReadoutTipsTests`, `TopBarModel` tests.

Run `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Ready|FullyQualifiedName~PlanningClock|FullyQualifiedName~TopBar|FullyQualifiedName~PanelModel|FullyQualifiedName~GameMenuAndReadout"` and `python tools/check_scene.py`.

The client trial with a slow loopback model server belongs to the "Try the feature" stage. Note in your report that it needs a small loopback server that answers slowly, written in the scratch folder and never committed.

### Documents

- `doc/ux/console-command-bar.md`:
  - lines 22, 23, 28 and 87 to 88: the clock is the longest current planning time of the commanders that are planning, as the host counts it, and N counts only those;
  - make the format `{mm:ss}` everywhere.
- `doc/ux/modes-and-transitions.md`: lines 29 and 33.
- `doc/multiplayer-v1.md` line 47 ("The client offers Ready once the AI commanders have committed"): Ready is held only while a commander is planning, as in the reference, where `isWaitingForPrecomputedAiOrders` is `anyCommanderIsPlanning()`. A seat that hasn't committed but doesn't plan no longer holds it.
- Between a view's arrival and the start of a commander's consultation, Ready can show "Ready" for a moment before the clock appears. The reference behaves the same way. Note it in your report if the trial shows it, and don't add a local clock for it.
- `doc/ux/top-bar.md`, or wherever the seat chip's "Thinking" is described: its clock is the seat's own planning time.

---

## Phase 2: Ranged, Air Strike and Missile Lines 25% Wider

### Presentation

Add `AgentWars.Presentation/Orders/OrderLineWidths.cs`:

- `public readonly record struct OrderLineWidths(double CoreHalf, double CasingHalf, double ArrowLength, double ArrowHalf)`.
- `Movement = (0.225, 0.4, 1.65, 0.9)`. These are today's values, moved here from `OrderLineLook`.
- `Attack = (0.28125, 0.5, 2.0625, 1.125)`, which is 25% more on every number. The arrowhead grows with the line (decisions log).
- `For(OrderLineStyle style)`: `Attack` for `AttackSolid`, `AttackDashed` and `AttackDotted`, `Movement` for the rest.
- **Air drops widen too.** `OrderLines` and `BattleOrderLines` draw air drops with `AttackDashed`, and `PlaybackScript` draws their flights as `Outbound` and `Return`, so they share the air strike's width (decisions log). Say so in the width table.
- `For(PlaybackLineKind kind)`: `Attack` for `Launch`, `Outbound`, `Return` and `Shot`.

### Godot

- Remove the four width constants from `OrderLineLook`, and give `Arrow` the widths: `Arrow(RoutePart part, OrderLineWidths widths)`.
- **`OrderLayer.Add`** takes an `OrderLineWidths`:
  - the spec lines pass `OrderLineWidths.For(style)`;
  - the invalid X passes `Movement`;
  - the reach outline passes `Movement` explicitly, with a comment that it isn't an order line and keeps its width.
- **`PlaybackLayer.BuildLine`** passes `OrderLineWidths.For(line.Kind)`.
- Dash patterns, `FlowSpeed`, lifts, colors and arcs stay as they are.

### Tests

Add `OrderLineWidthsTests`:

- every attack style and playback kind is 1.25 times `Movement`, field by field;
- both movement styles are `Movement`;
- `Attack.CoreHalf == 0.28125` and `Attack.CasingHalf == 0.5`.

Run them, build, and run `python tools/check_scene.py`.

Take one before and one after picture of a ranged aim, a missile and an air strike on the world map, with `docshot=ranged-attack-target load=<world-orders.sqlite>` (made by `SampleOrderMatchTests` with `AGENT_WARS_SAMPLE_ORDERS`), `docshot=missile-launch` and `docshot=air-strike match=western_europe sides=4 seed=7`. Check a battle's line by eye in the "Try the feature" stage. The documentation pictures are retaken in Phase 19.

### Documents

`doc/ux/map-overlays.md`:

- **The width table:** add an attack row for ranged attacks, air strikes, air drops and missile strikes. The line is 0.05625 of a hex and the casing 0.021875 on each side. The arrowhead is 0.20625 long and 0.225 wide. The movement rows stay.
- **The width deviation at line 83:** movement and attack lines differ, the owner's request of December 26, 2026, a partial revert of the halving for these three kinds.
  - Correct the share of a coin, because the drawn coin has radius 2.0, so it is 4 units wide.
  - A movement line is 0.45/4 = 0.11 of its width, and an attack line 0.5625/4 = 0.14, against the reference's 0.07.
  - The reach outline keeps the movement width.

---

## Phase 3: A Hosted Load Starts With Planning Off

### Prove It First

1. List every caller of `HostedMatchPlan.ForLoaded` and every way a loaded hosted match is built: the client's lobby, `host=on load=`, `dedicated --load` and `host --load`. Read what `doc/save-files.md`, `doc/multiplayer-v1.md` and AGENTS.md say about planning after a load on each path.
2. Write a Host test, for example `HostedLoadPlanningTests` in `AgentWars.Host.Tests/Hosting/`.
   - It builds the plan of a loaded match the way the client's hosted lobby does, with a seat led by a model.
   - It asserts that the session's commander options have planning off, and that no model request is made before Start.
   - Use `FakeModelCalls` or the `ScriptedModelServer` with a reply that never comes. Wait on a condition, not a fixed time.
3. Run it.
   - If it **passes**, the code was misread. Log an Agent row, keep the test as a guard, and skip the fix.
   - If it **fails**, go on.

### Fix

The reviewer found these paths (decisions log). Check them again before you change anything:

- **The client's hosted lobby** (`HostedLobbies.BeginLoaded`, which serves the lobby's Load saved match and `host=on load=`) is the only path to change. Set `AutoStartAi = false` on the plan there, not in `HostedMatchPlan.ForLoaded`. Only the host player of an in-process hosted match has commander controls (`HostedCommanderControls`), and that player can press Start.
- **`DedicatedLobby.ForLoaded`** (`dedicated --load`) calls the same `ForLoaded`. Nobody there can press Start, because a joined client has no commander controls. It keeps planning on. Say so in a comment.
- **The console's `host --load` and `local --load`** go through `LocalMatchLoad`. They keep their present value. Read it, and name it in your report.
- **The next lobby.** `NextLobby` copies `plan.AutoStartAi` into the plan of the match after it. Without a fix, a New match after a loaded hosted match would start with planning off as well. When the last plan was a loaded one (`plan.Loaded is not null`), the next plan takes the default for a fresh match (`true`), not the loaded match's `false`.
- Keep this change apart from the Command tab work: if commits are allowed, it is a commit of its own.

### Tests

- **The new test:** a loaded match in the client's hosted lobby has planning off, and no model is called before Start.
- **The guards:** a `DedicatedLobby.ForLoaded` plan keeps `AutoStartAi` true, and `NextLobby.After` (or the method that makes it) gives `AutoStartAi` true after a loaded plan whose own value is false.
- **The existing tests:** `LoadRunTests` and the `HostedMatchPlan`, `NextLobby` and `DedicatedLobby` tests. Run `dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~HostedLoad|FullyQualifiedName~HostedMatchPlan|FullyQualifiedName~LoadRun|FullyQualifiedName~NextLobby|FullyQualifiedName~DedicatedLobby"`.

### Documents

- `doc/save-files.md` line 180: name the client's hosted lobby and `host=on load=`. Say that a dedicated host's load and the console's loads keep planning on because nobody there can press Start, and that a New match after a loaded one starts with planning on.
- `doc/multiplayer-v1.md`, if it describes a loaded lobby's start.

---

## Phase 4: The Console Opens on Command When a Saved Match Resumes

### Presentation

1. Add `AgentWars.Presentation/Panels/ConsoleLaunch.cs` with `public static ConsoleTab? TabFor(bool loaded, bool finished, bool hasHexes)`.
   - It returns `ConsoleTab.Command` for a loaded, live match with hexes, and null otherwise.
   - A fresh match, a finished match and a recording get null, as the reference's `consoleTabIdForLiveMatchLaunch` does (decisions log).
2. In `ConsoleState`, add `OpenedOn(ConsoleTab tab)`, which returns the state unfolded with that tab selected. It is like the reference's `expandedConsoleTabState`, and unlike `Click` it never folds. Keep `IsEnabled`: a disabled tab leaves the state as it is.

### Godot

1. Carry "this match was loaded" into the started match. Add `bool Loaded` to `Started`, or the record that `GameClient.ShowMatch` receives:
   - **solo:** set by `SavedMatchStarter.RunAsync`, which every solo load goes through. Don't read `SoloLoadFlow`'s `LoadedName`, which stays set until another solo start and is blanked for hosted matches;
   - **hosted:** from `LobbyInput.Loaded` (`JoinedLobby`) for the host player and for guests alike, so every seat of a loaded match opens on Command (decisions log);
   - **`load=` with `host=on`:** follows the hosted path.
2. When the first view of a `PlayedMatch` arrives, call `ConsoleLaunch.TabFor(started.Loaded, view.Result is not null, the map has hexes)`. If it gives a tab, open the console on it once, through a new `ConsoleFrame` method that applies `OpenedOn`.
   - `PlayedMatch.cs` (598), `JoinFlow.cs` (599) and `ConsoleFrame.cs` (583) have no room, so put the logic in a small new type or move a helper out.
   - A guest who rejoins a running match gets no lobby state, so the console stays folded. That is a rejoin and not a resume.
   - Later views don't open it again. Pressing Start still folds the console and keeps the tab (`FoldKeepingTab`).
3. Check each way in by reading the code, and list them in your report:
   - Continue on the title screen;
   - Load game… on the title screen, the new-game screen and the game menu;
   - `load=`;
   - the lobby's Load saved match;
   - `host=on load=`.

### Tests

- `ConsoleLaunchTests`: loaded and live gives Command; fresh, finished or no hexes gives null.
- `ConsoleStateTests` or `ConsoleStateReplayTests`: `OpenedOn` unfolds, never folds an unfolded console, and leaves the state alone for a disabled tab.
- Run them, build, and run `python tools/check_scene.py`.

### Documents

- `doc/ux/console.md`, lines 11 and 34: a match starts folded, except a reopened live match, which opens on Command.
- `doc/ux/opponent-tab-commander.md`:
  - line 43: the loaded match opens on this tab;
  - lines 13 and 62: correct "opens on" to "is selected while folded" for observing.
- `doc/save-files.md`, near line 180.
- `doc/how-to-play.md`: where it describes loading a game, say that it opens on the Command tab.
- The reference does the same, so there is no Known Deviation.

### Documentation Shot Stages

The `sample-orders` and `sample-battles` pictures load a saved match, so their console now opens unfolded and covers the right of the map, where the stages aim and click. Make those stages fold the console first, by pressing the selected rail button (`AgentWars.Godot/DocShots/`). The shots whose subject is the console keep it. Phase 19 takes the pictures and checks each.

---

## Phase 5: The Program's AW Icon

1. Take the picture from the reference without changing it. Run a one-off Python script kept in your scratch folder with `python -I`:
   - read the bytes of `git -C ../agent-wars-public show v3.10.3:build/icon.ico` into memory;
   - open them with Pillow;
   - save `AgentWars.Godot/Assets/Icon/icon.png` (256 by 256);
   - save `AgentWars.Godot/Assets/Icon/icon.ico` with the sizes 16, 24, 32, 48, 64, 128 and 256.
   Don't commit the script.
2. Look at the 16 and 32 px images by eye, at their own size and enlarged. If the letters can't be read at 16 px, say so in your report. Don't redraw the letters: the list prefers an SVG only "if that stays sharp", and the reference's own picture keeps its look.
3. **`project.godot`:** set `config/icon="res://Assets/Icon/icon.png"` and `config/windows_native_icon="res://Assets/Icon/icon.ico"`.
4. **`export_presets.cfg`:**
   - give the Windows preset `application/icon="res://Assets/Icon/icon.ico"`;
   - give the macOS preset `application/icon="res://Assets/Icon/icon.png"`.
   - Check that the export keeps `icon.ico`, which isn't a Godot resource. If it doesn't, add `*.ico` to the presets' `include_filter`.
5. Import, keep `icon.png.import`, and undo unrelated `.import` rewrites.
6. **Checks:**
   - One run of the client in a window with a scratch profile. Look at the title bar and the taskbar, and take a screenshot of the desktop region if you can.
   - `python -m tools.export_client --clean --maps western_europe`, then the exported program's file icon in Explorer and its window.
   - `python -m tools.export_client --platform linux --maps none --clean` and `--platform macos --maps none --clean`. Both must still export; `--maps none` reports the missing map as the tool says.
   - Check that the macOS zip holds `Agent Wars.app/Contents/Resources/icon.icns` or Godot's equivalent. List the names with Python's `zipfile`.
7. `python -m unittest tools.tests.test_export_client tools.tests.test_export_platforms`.

### Documents

- `doc/licensing-and-data-v1.md`: the icon is the reference's `build/icon.ico` at `v3.10.3`, the owner's own work under the MIT license, so it needs no notice (decisions log).
- `doc/release-checklist.md`: one line that the icon comes from `project.godot` and the presets, and that Godot 4.7.2 needs no rcedit.
- `doc/ux/title-screen.md`: where it describes the window, say that it carries the AW icon.

---

## Phase 6: The Window First Appears at Its Starting Size

Approach (decisions log): the window starts off the screen, and `Main` moves it into place once its size is set.

1. **`project.godot`, `[display]`:** set `window/size/initial_position_type=0` (Absolute) and `window/size/initial_position=Vector2i(-20000, -20000)`.
   - Don't use −32000: Windows puts a minimized window at (−32000, −32000), and the shell and `GetWindowPlacement` treat that place specially (decisions log).
   - Any place off every screen will do. Even large multi-monitor desktops lie well within ±20000.
   - Read Godot 4.7.2's documentation of these settings, and the property names in the engine's own project settings, to confirm the names and values.
   - Check that the engine doesn't move an off-screen start back onto a screen. If it does, the window shows at 1152 by 648 as today: log an Agent row and report it.
2. **`Main.PlaceWindow`** keeps its rules, and in every case ends with the window on the screen:
   - **A normal start:** size and position from `OpeningWindow.For`, as today. It is already on the screen.
   - **A run whose size comes from the engine (`--resolution`) or that is fixed (`screenshot=`, `measure=`, `buildtime=`):** center the window at its current size on the primary screen's work area. The docshot and measure code then places its own borderless window at (0, 0), as today.
   - **A window that isn't Windowed** at this point (a saved mode doesn't apply yet): center it the same way.
   - **Headless:** nothing.
   Put "center a size in a work area" in `OpeningWindow` as a pure function with a test (for example `OpeningWindow.Centered(left, top, width, height, windowWidth, windowHeight)`).
   - **Draw before you show.** `Main` waits for a frame at the new size before it adds the screens. Where Godot draws an off-screen window, set the size, wait for that frame, and only then move the window onto the screen, so it never appears with an undrawn part.
   - **A window that starts Maximized, Minimized or Full screen** (an engine option, or a shortcut's Run setting) keeps a windowed rectangle to return to, which is now off the screen. Make sure that rectangle is centered on the screen too, for example by setting Windowed, centering and restoring the mode, so a player never restores to an invisible window. Check `--maximized`, `--fullscreen` and a minimized start.
3. **`ApplySavedMode`** still runs before the first frame. A saved Borderless or Full screen window then appears straight in that mode, from off the screen. Check that the engine's full screen modes take the right screen, and if one shows on another screen, move the window to the primary work area before switching.
4. **The map proof** goes through `PlaceWindow` as today.
5. Measure on Windows with `PrintWindow`, as `81c0e6ed` did (a script in your scratch folder):
   - record the window's rectangle and contents for the first second of a start, three times;
   - do it windowed and with a saved Borderless choice;
   - check that it never shows on the screen at 1152 by 648, that the taskbar button appears once, and that focus moves to it once;
   - write the result in your report.
6. A start that is worse than today, such as a flashing taskbar button or focus taken twice, means stop: undo this phase, log an Agent row, and report it.
7. **The exports:** `python -m tools.export_client --clean --maps western_europe` must still pass its picture check. The Linux and macOS exports from Phase 5 must still export. Write in your report that Wayland and macOS may ignore the position, in which case the window appears as today.

### Tests

`OpeningWindowTests`: centering, a window larger than the work area, and a work area with an offset. Run them, build, and run `python tools/check_scene.py`.

### Documents

- `doc/ux/title-screen.md` line 36: the window starts off the screen and appears at its starting size, or straight in a saved mode.
- `doc/ux/settings.md`: line 68 adds `buildtime=`, and line 67 says how a saved mode comes up.

---

## Phase 7: One 6 px Radius for Every Panel

1. Add `public const int PanelRadius = 6;` to `AgentWars.Presentation/Style/ChromeMetrics.cs`, with an orienting comment: the selection panel's 6 px, the reference's `static/selectionChrome.css`, the owner's decision of December 26, 2026. Add a test to `ChromeMetricsTests`.
2. **`ChromeTheme.PanelBox`:**
   - Replace the `radius` parameter with a corner choice that defaults to all four corners at `PanelRadius`. Something like an optional `PanelCorners` flags value, so a docked panel can round only its free corners.
   - Change every caller listed under What the Planner Found to the default.
   - Make the theme's `PopupMenu` box use `PanelRadius`.
   - Make `SelectionPanel.PanelBox`, `TooltipLayer` and `ChartTooltip` use the constant.
   - The theme's `PanelContainer` default already uses 6: point it at the constant.
3. **Search again** for `SetCornerRadiusAll`, `CornerRadius` and `new StyleBoxFlat` under `AgentWars.Godot`. Write in your report each panel frame you changed and each small part you left alone, by the list's rule: buttons, chips, badges, cards, pills, tabs, fields, swatches, dice chips, build markers and the replay seek bar keep their corners. `BattleListDialog`'s inner table frame is a part.
4. **Content at the edge:**
   - `GameMenu`: give the outer box a top and bottom margin of at least `PanelRadius`, or round the first and last row hovers on their outer corners.
   - `LobbyFrame`: replace the square `_clip` with a clip that follows the rounded box (`ClipChildren` on a `Panel` drawn with the same rounded box), or inset it by the radius.
   - `ChatPanel` (0 margins): check its grip strip and tabs at the corners.
   - `SelectionPanel.FlatEnd`: already 6 px today, so check only.
   - Look at each in one picture.
5. **Docked bars** stay square. A panel that touches the window's edge, or the console, on one side rounds only its free corners.
6. Build, and run `python tools/check_scene.py`.
7. **Pictures:** take one with `panel=settings-computer`, `panel=game-options` and `panel=load-seats` and a match with the game menu open if a docshot exists, and one with `docshot=messages-whole-screen` from `tools/doc_shots/shots.json`. Look at the corners.

### Documents

- `doc/ui-style-guide.md` line 27: every panel, popup and dialog has 6 px corners. Small parts keep their own: buttons and fields 2 px, Ready 4 px, chips 10 px.
- `doc/ux-specification.md`: add one line under its Known Deviations, or its style section if it has one, recording the owner's decision.
- The element documents that give a panel's corner size: search `doc/ux/` for "px corner", "radius" and "rounded".

---

## Phase 8: The Minimap's Rounded Frame, Buttons, Layer Popup and Legend Gaps

### Presentation

1. **`LegendPlacement`:**
   - `Gap = 6`, and fix the doc comment.
   - The "under" place takes the bottom of the layer popup when it shows, not the panel's: pass the bottom that `MinimapPanel` gives it.
   - Update `TheLegendOpensBesideThePanelOrUnderItOnANarrowMap` with the new numbers.
2. Add `AgentWars.Presentation/Panels/MinimapCorners.cs`:
   - `public const double PopupGap = 6`;
   - `public static PanelCorners CollapseButton(bool collapsed)`: the top-left corner only when open, all four when collapsed, because the collapsed panel is the button;
   - `public static PanelCorners LayerButton()`: the bottom-left corner.
   - Use the same flags type as `PanelBox`. If that type lives in Godot, put a Presentation enum here and map it.
   - Add tests.

### Godot

1. **`MinimapPanel._Draw`:**
   - Draw the frame with a `StyleBoxFlat` (`ChromeTheme.PanelBox`, Panel fill, Border edge, `PanelRadius`) through `DrawStyleBox`.
   - Clip the picture, the unexplored fill and the footprint to the rounded frame. For example, move them into a child `Control` that draws them, under a parent `Panel` with the rounded box and `ClipChildren = ClipChildrenMode.Only`, or another way that keeps the corners clean. Check the corners at 1,080 px.
2. **The layer row** becomes a popup of its own:
   - `MinimapTabRow` is no longer joined to the panel. It stands `MinimapCorners.PopupGap` below the panel's bottom edge, in a `PanelContainer` framed by `PanelBox`. Its tabs and dividers keep their look inside.
   - The panel no longer grows by `RowHeight`.
   - `MinimapPanel` sets `ClipContents`, which would clip a row below its edge. Clip only the picture (step 1) and turn `ClipContents` off, or make the row a sibling that follows the panel's visibility (`ReplayScreen` hides the minimap).
   - The row slides and hides with the collapse, shows and hides with the layer button, and keeps its 280 width. Make that width the panel's constant, not a literal.
   - Whatever reads the panel's height for the space the map and other panels leave (`Size.Y`, `ObstacleRight`, `PlaceLegend`, `MatchWaiting`'s banner) now reads the row popup's bottom when it shows.
   - `_tabsToggle` moves to the panel's own bottom-left corner, which is the picture's bottom now that the row is outside.
3. **The two buttons:**
   - Fill with `ChromeColors.Panel`, edge `ChromeColors.Border` (1 px), radius `PanelRadius` only on the corners `MinimapCorners` gives, other corners square.
   - Place each button flush in its corner, not inset by 1 px as today, so its border lies on the minimap's border and no sliver shows between two curves. The collapsed panel and its button are the same size.
   - **Hover:** `ChromeColors.Raised`. **Pressed:** `ChromeColors.Divider`. **Focus:** an outline in `ChromeColors.Accent`.
   - Chevrons and icons in `ChromeColors.Text`. Check they read in a picture.
4. **The legend:** `LegendPanel` uses the default `PanelBox`, so 6 px.
5. Fix the class summary ("lower right") of `MinimapPanel`.
6. Build, and run `python tools/check_scene.py`. Take one picture with the row and the legend open, open and collapsed, at 1920 by 1080.

### Tests

`MinimapTabsTests` (legend placement) and `MinimapCornersTests`.

### Documents

- `doc/ux/minimap.md`:
  - lines 17 and 18: the buttons' look, the row as a popup 6 px below;
  - Known Deviations: the owner's decision of December 26, 2026, on 6 px corners, dark buttons, a separate row popup and 6 px gaps.
- `doc/ux/terrain-legend.md` line 22: 6 px beside, and 6 px under the row popup or the panel.

---

## Phase 9: The New Unit Symbols

The owner chose symbols printed flat, and the raised symbols' reader cannot read the new files, so the raised symbols go first.

1. **Remove the raised symbols.**
   - `SymbolRelief`, `SymbolSvgReader`, `UnitSymbols`, `SymbolMeshData`, `SymbolWinding`, `SymbolDetail` and `SymbolBand`, with their tests. Check each with a search before you delete it. `SymbolOutline` and `SymbolRegion` stay for `ChamferedLetters`.
   - `SymbolRegionTests` reads the six files through `UnitSymbols`: keep its tests on hand-written outlines, and drop the two that are about the files.
   - The `units/*.svg` `EmbeddedResource` line of `AgentWars.Presentation.csproj`.
   - The relief meshes and materials of `UnitCoinKit`, the `Relief` node of `CoinStack`, and `MapDrawOrder.CoinSymbols` if nothing else reads it.
   - `LookEffect.Symbols` and its `EffectRows` row. Fix `MapLaunchOptionsTests` and `EffectSetTests`. A stored file or `effects-off=` that names it is ignored and logged by the existing code.
2. **The history scan's rules.** The planner found nothing in the files with the built-in kinds, so add no line to `tools/history_scan/allowed.tsv`: an entry that matches nothing is reported as stale. Run `python -m tools.history_scan` once the files are committed, or its scanner functions on the loose files before that, and add a reviewed line only for a real finding.
3. **Copy the files.** Copy `symbols/{infantry,armor,naval,air,missile,mixed}.svg` over the files of the same names in `AgentWars.Godot/Assets/Units/`, byte for byte, metadata included. Don't edit the shapes.
4. **Reimport** with the Godot import command. Keep the six `.svg.import` files, which should keep `svg/scale=6.0`. Write in your report any warning the importer gives.
5. **Remove the mixed symbol's special size.** Every file now has the same viewBox, so remove `MixedShare` from `CoinStack`. The coins are replaced in Phase 11, but they must look right in between.
6. **Check every place that shows a symbol:** the selection panel, the build popup, reports, dice chips, the lobby's forces, tips (`TipPictures`) and the new-game screen. Use `docshot=stack-select-1`, `docshot=unit-building` and one picture of the new-game screen with `screenshot=` and `sides=3`. List any symbol that looks clipped or off center, and don't restyle the place.
7. Build, run `python tools/check_scene.py` and `dotnet test AgentWars.Guardrails.Tests`, and run the tests whose names contain `Symbol`, `Effect`, `MapLaunchOptions` and `Splash`.

### Documents

- `doc/ux/map-surface.md` line 77: the symbols are the owner's set of December 26, 2026, which replace the reference's `static/units/*.svg` and print flat. Their `<metadata>` holds the content credentials. Remove the raised symbols from the Known Deviations.
- `doc/ux/settings.md`: MAP EFFECTS loses Unit symbols.
- **AGENTS.md:** the `effects-off` list in the Running the Map table loses `symbols`.
- `doc/licensing-and-data-v1.md`: the same source note, with no notice needed (decisions log).

---

## Phase 10: The Geometry of Pieces and Build Panels, in Presentation

No visual change yet. Every number here comes from the spec's Dimension Reference with R = 2.0.

1. **`AgentWars.Presentation/Surface/PieceGeometry.cs`**, a static class of constants and small functions with orienting comments:
   - **The base and the layers:** `Radius = 2.0` (with a comment: 0.4 of the nominal hex edge, the owner's decision); `LayerThickness = 0.19 R`; `Chamfer = 0.04 R`; `MaxLayers = 20`, the spec's named constant; `Lift = 1.6 R` (3.2).
   - **Stalk, foot and shadow:** `StalkRadius = 0.05 R`; `FootRadius = 0.13 R`; `ShadowDiameter = 2.7 R`; `ShadowDarkness = 0.55`.
   - **Top face:** `RingCenter = 0.84 R`; `RingWidth = 0.06 R`; `SymbolSquare = 1.45 R`.
   - **Tabs:** `TabRadius = 0.45 R`; `TabThickness = 0.19 R`.
   - `LayersOf(int count) => Math.Clamp(count, 1, MaxLayers)`.
   - `StackHeight(int layers)`.
   - `UndersideHeight(double groundAtCenter) => groundAtCenter + Lift`.
   - **Tab places**, in the piece's own frame, which turns with the camera:
     - `CountTabCenter(int layers)`: on the rim at 45 degrees from the viewer's right toward the far side, its middle level with the top of the stack;
     - `MarkerTabCenter(int layers, int index)`: index 0 on the near rim; further markers along the near rim, alternating left and right, far enough apart not to overlap.
     - Say which way is "far" in the frame.
   - `Yaw(double cameraYawDegrees)`: the piece's turn about the vertical axis that keeps the symbol upright for the viewer.
2. **`AgentWars.Presentation/Surface/PieceMesh.cs`:** `Layers(int count)` returns positions, normals and indices for a stack of `count` layers in one mesh.
   - Each layer is a cylinder of radius R with a top chamfer of `Chamfer` and a shallow groove near its bottom edge, so layers read apart.
   - It has smooth normals around the side and flat normals on the top and the chamfer.
   - Give it 48 segments, and make the count a constant.
   - `Tab()` is one layer at `TabRadius`. `Ring(inner, outer)` is a flat annulus. `Stalk` and `Foot` may use Godot's primitive meshes with the geometry's sizes.
3. **`AgentWars.Presentation/Surface/PiecePick.cs`:** `double? Hit(GroundRayStart ray, PieceShape shape)` returns the distance along the ray to the first hit on the stack's vertical cylinder (underside to top) or on any tab's cylinder.
   - `PieceShape` holds the world center of the underside, the layers, the yaw and whether a count tab or marker tabs show.
   - A piece is hit on its visible solid, not by a radius around a point.
4. **`AgentWars.Presentation/Build/PanelGeometry.cs`:**
   - **The board:** `Width = 2.16 R`, `Height = 0.64 R`, `Thickness = 0.06 R`, `LeanDegrees = 28`, `Clearance = 0.48 R`.
   - **Posts and border:** `PostRadius = 0.04 R`, `PostInset = 1/7`, `BorderShare = 0.04`.
   - **Face content:** `IconShare = 0.45`, `TextShare = 0.40`.
   - **Placement:** `FromCenter = 1.5 R`.
   - **Colors:** `Cream = #EFE6CF`, `OffFill = #141414`, `Border = #0B0F12`, `Post = #2B2F33`. These may live in `ChromeColors` or a new `PieceColors`; one place for the cream, which pieces use too.
   - `Place(double centerX, double centerZ, double cameraYawDegrees)` gives the board's center on the ground plane, `1.5 R` from the hex center toward the camera, and its yaw facing the camera.
   - `FaceCorners(PanelPlace place, double groundHeight)` gives the four world corners of the leaned face, for presses and screen boxes.
5. **Glyph move:** in `InfraGlyphs`, add a way to lay the glyphs out on the far side of the hex center from the camera when the hex shows a panel: take the camera's yaw and a "panel shown" flag, and keep the old layout without a panel. The Godot side uses it in Phase 14.
6. **Tests:**
   - `PieceGeometryTests`: every value against the spec's table at R = 2.0; `LayersOf(1, 4, 20, 22)` gives 1, 4, 20, 20; the count tab's center lies on the rim at 45 degrees; the marker tab's on the near rim; tab middles level with the top; two markers don't overlap.
   - `PieceMeshTests`: vertex counts, bounds (radius, height), chamfer and groove present, normals unit length, triangles facing out.
   - `PiecePickTests`: a ray through the stack, past it, through a tab only, from above onto the top face; the nearer of two pieces.
   - `PanelGeometryTests`: a face 1.5 R toward the camera for four yaws; the lean; the corners' heights from the clearance.
   - `InfraGlyphsTests`: the far-side layout.
   Run `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Piece|FullyQualifiedName~PanelGeometry|FullyQualifiedName~InfraGlyphs"`.

---

## Phase 11: Pieces Replace Coins

Take the frame times of the four views on the global map and Western Europe first, as under Pictures and Measurements, and keep them for Phase 14's comparison.

1. **`UnitPiece`** (`AgentWars.Godot/Terrain/UnitPiece.cs`) replaces `CoinStack` for units. Keep each file under 600 lines; split the tabs into `PieceTabs` if needed.
   - **The body:** one `MeshInstance3D` whose mesh is the kit's cached `PieceMesh.Layers(n)` for n = 1 to 20.
   - **The top face:** a cream ring (the kit's `Ring` mesh) and the symbol quad, both lying on the top face, 0.002 R above it.
   - **The symbol:**
     - the quad is `SymbolSquare` wide;
     - its material is lit (`ShadingMode.PerPixel`), with `Assets/Units/{name}.svg` tinted cream, or the Neutral and mixed glyph colors;
     - it is mirrored by a negative X scale for AI and Neutral seats, as today;
     - the mixed symbol is never mirrored.
   - **The stalk and the foot**, in the body's color.
   - **The count tab:** a tab mesh and a cream ring on its top, with a `Label3D` lying flat on it.
     - The label is not billboard, not `FixedSize`, and `Shaded = true`, in `ChromeTheme.Bold`, cream.
     - One digit is half the tab's diameter tall. Two or more digits shrink to fit inside the ring.
     - It shows the true count when the count is 2 or more.
   - **Marker tabs:** today's one marker is `¤` on a pile that holds a mercenary. List any other marker you find in the code.
   - **Turning:** `Face(yaw)` turns the root about the vertical axis by `PieceGeometry.Yaw`. It never pitches or rolls.
2. **Materials** (`UnitPieceKit`, replacing `UnitCoinKit`'s coin parts):
   - lit, roughness 0.5, metallic 0.05, cached by color and alpha;
   - `CastShadow` off on every part of a piece;
   - solid parts in the transparent pass with a depth pre-pass at `MapDrawOrder.CoinBodies`, as today, so place names stay under them; see-through parts (`alpha < 1`) with alpha and depth draw always.
   - Check in one close picture that the lit top reads as the side color's hue. If it looks washed out or too dark, change the material (albedo energy, a small emission of the same color, roughness), never the hue. Report what you chose. Sides must look darker than the top.
3. **Placement in `UnitLayer`:**
   - the underside at `PieceGeometry.UndersideHeight(ground.HeightAt(x, z))`, which is the ground at the hex center, or the water surface: check what `DrawnGround.HeightAt` returns over water. A lift from flight or selection is added on top, as today.
   - The stalk runs from the ground at the center to the underside, and the foot sits on the ground. `TokenStem` goes.
   - **Picking:** `PickCoin` becomes `PickPiece(ray)`, which returns the cell and the distance of the nearest `PiecePick.Hit`. Last-seen pieces are still not picked. Update `MapHover` and `MapInput` to use the cell as before.
4. **The look of a pile** keeps its rules (`CoinLooks` becomes `PieceLooks`, with the same tested colors):
   - the side color with cream for a seat;
   - Neutral's `#141414` with `#D9D9D9`;
   - a mixed-owner pile's `#B0B0B0` with `#222222`, layers counting every unit shown;
   - the mixed symbol for several types;
   - mirroring as today;
   - **units aboard** a carrier count in their hex's layers and count tab, as they count in today's badge, and get no piece of their own (map-surface.md, Units aboard).
   Replace "white" with cream for seats.
5. **Readers of the coin's height or size** (planner's call):
   - point `MapScreenPoints`, `CombatMarks`, `SightLayer` (`coin_radius`) and `CoinBadgeSize` at `PieceGeometry`;
   - keep the hints' free circle at today's 1.9 units, as a named constant in `HintPlacement` (`FreeRadius`), so no tree moves.
   - List in your report any overlay that now collides with a piece.
6. `TokenLayer`, `WreckLayer`, `UnitWarmUp` and `TokenDocShots` still use `CoinStack` until Phase 12, so leave them building.
   - Selection, the pulse and the hover outline must still work when this phase ends: retype `StackLifts`, `SelectionPulse` and `HoverOutlines` as `UnitLayer` needs.
   - `LoadedOrderDocShots` clicks a set number of pixels above `CoinBottomOf` to hit a coin. Aim those clicks at the piece.
7. Build, run `python tools/check_scene.py`, and run the Phase 10 tests.
8. **Pictures:** take one close and one middle picture of Western Europe (`match=western_europe sides=3 seed=1 battles=off`) with `view=close`, `view=middle` and `turn=90`. Check acceptance checks 1 to 11, 13 and 14 of the spec by eye, and list the result of each.
9. **High relief** (decisions log): the lift is now measured from the ground at the hex center, no longer from the highest ground under the coin.
   - Take one close picture with `relief=high` over high mountains, such as the Alps on Western Europe or the Himalaya on the global map.
   - Report any ground, tree or block that reaches a piece's underside or its tabs.
   - Don't change the owner's lift because of what you find. Report it instead.
10. **A battle:** one picture of a battle's pieces, with the map proof's `battle=<cell>` (its sample pieces) and in a match battle if the "Try" stage allows. Check the tactical entry markers against the new piece height. List any collision.

### Documents

`doc/ux/map-surface.md`, Units:

- Rewrite it for pieces: layers up to 20, the count tab, marker tabs, the top face, the stalk and foot, the lift of 3.2 from the ground at the hex center, turning with the camera, the lit material, Neutral and mixed colors, mirroring.
- Inputs and Responses line 168: a press tests the pieces' solids first.
- `doc/how-to-play.md`: the unit tokens (lines 133, 134 and 148), the mercenary mark at line 302 (now a marker tab) and the faded coin at line 420.
- Known Deviations, The User's Decisions:
  - replace "Coins are solid and have a stem", "Coins face the camera", "Raised symbols" and "A rounded, lit rim and a badge" with one entry on hovering pieces (the owner's decision of December 26, 2026, the spec);
  - under "Colors that tell a seat are not lit", say pieces are lit now, by the spec.

---

## Phase 12: The Pieces' Ground Shadow, Selection, Hover, Fades, Flights, Wrecks and Samples

1. **The ground shadow:**
   - One `Decal` for each piece, `ShadowDiameter` wide, with a shared radial texture: 55% black at the center, fading smoothly to 0 at the edge. Make it a small `GradientTexture2D` or a generated image.
   - Its box is tall enough to reach the ground on slopes.
   - No render layer is used today, so everything is on layer 1. The smallest change is to put the terrain and water meshes on layer 2 as well and give the decal only layer 2.
   - Its `CullMask` takes only the terrain's and the water surface's render layers. The spec puts the shadow on the water of a water hex. Give pieces, panels and every other layer that must not receive it a render layer of their own if they share layer 1 with the terrain today, and say which layers you used in `MapDrawOrder` or a new `MapLayers` class.
   - On a long-wrapping world, check the column parents.
   - **The engine's limit** (decisions log). Forward+ puts decals in the same clustered element budget as lights and reflection probes, `rendering/limits/cluster_builder/max_clustered_elements`, 512 by default.
     - Count the piles in view in the global map's wide view of a six-side match, Neutral included, and look for the engine's cluster warning in the output.
     - If the count can come near the limit in play, raise the setting in `project.godot` with a comment, or draw the shadows as ground-following quads (a `MultiMesh`) in place of decals. Say which in your report.
   - The light shadow-only copy of today's coins goes (the owner's request in the spec).
2. **Selection:**
   - Every ring on the piece (the top face's and each tab's) turns `ChromeColors.Selection` gold.
   - The pulsing ground ring and the small lift stay. The ring now lies at the ground under the lifted piece: recompute its place from the lift.
3. **Hover:** the hover outline becomes a ring at the top face's rim (the kit's `HoverRing`, built at R), shown on the player's own piece under the pointer, as today.
4. **Fades and last-seen:** the same alpha steps (`FadeStep`, 0.5 and 0.3) on every part: layers, tabs, rings, symbol, stalk, foot. The shadow fades with them.
5. **Flights:** a flying piece moves as one, on today's arc heights. The foot and shadow follow the ground along the way. Hide the stalk and the foot while it flies if the arc makes them read wrong, and say so in your report.
6. **Wrecks** (`WreckLayer`): a lost piece of one layer without a stalk, foot or shadow, falling and sinking as today. Keep the tilt of today's fall, because lost coins that fall is a state to keep.
7. **The map proof's sample coins** (`TokenLayer`) and `TokenDocShots` use pieces without a stalk, at `SampleHover`. Point `UnitWarmUp` at pieces.
8. **Remove the old coin code:**
   - `CoinStack`, the coin parts of `UnitCoinKit`, `CoinRim`, `CoinEdge`, `HoverOutline`'s coin sizes if unused and `TokenStem`;
   - `TokenPlacement`, with its tests, once nothing reads it, and `CoinBadgeSize` with `BadgeSizer`, because the count lies on its tab at a world size (decisions log);
   - **Keep the tests that guard behavior.** `TokenVisibilityTests` checks that no hex's token is hidden by relief: rewrite it for a piece, with its middle at the ground at the hex center plus the lift and half a layer. The plan reviewer ran that change on both maps at default and high relief and it found no failure. `SightMeshTests` and `PlacementTests` read `TokenPlacement.Radius`: point them at the new constants;
   - `CoinNodes`, once `CoinMask` no longer needs it. `CoinMask` goes in Phase 14, so keep `CoinNodes.Group` on pieces until then.
9. **Remove** `LookEffect.Rims` with its `EffectRows` row, and fix `MapLaunchOptionsTests` and `EffectSetTests`. A stored file or `effects-off=` that names them is ignored and logged by the existing code.
10. Build, run `python tools/check_scene.py`, run `dotnet test AgentWars.Guardrails.Tests`, and run the Presentation tests whose names contain `Piece`, `Effect`, `MapLaunchOptions`, `Wreck`, `Hint`, `Placement`, `TokenVisibility` and `SightMesh`.
11. **Pictures:**
    - one close picture with a selected stack and a last-seen enemy;
    - a playback that moves and flies, with `docshot=air-strike` and the "Try" stage for motion;
    - `docshot=token-mercenary`.
    Check acceptance checks 4, 7, 12 and 20.

### Documents

- **`doc/ux/map-surface.md`:**
  - the Units states;
  - Selection, Scale, Names and Lines;
  - Known Deviations "The gold ring pulses…" and "The gold ring lies on the ground";
  - remove coin rims from "Each effect can be switched off…";
  - list each state kept or changed, as the list asks.
- **`doc/ux/settings.md`** lines 19 and so on: MAP EFFECTS loses Coin rims.
- **AGENTS.md:** the `effects-off` list in the Running the Map table loses `rims`.
- **The other element documents:** `selection-model.md` (rings and lift), `stack-callout.md` (the anchor), `resolution-playback.md` (moving pieces, wrecks) and `tactical-battle-controls.md` (pieces in a battle).

---

## Phase 13: The Build Panel Model, in Presentation

Today two things draw on a held hex. The markers (`BuildMarkers`, live matches only) say which hexes offer a popup. The labels (`HexOverlays`, drawn by `InspectionLayer`) show in every mode: live, watching, the turn-history playback and a recording. Dice chips hide the markers and not the labels. The panel model keeps both facts.

1. **`AgentWars.Presentation/Build/BuildPanel.cs`:** `public sealed record BuildPanel(HexCell Cell, string Text, bool Offered, bool Selected, bool IsHire, string? Tip)`. `Offered` means the hex offers the player a build or hire popup. It decides the fill, not whether a press is taken at this moment.
2. **`AgentWars.Presentation/Build/BuildPanels.cs`:** `Of(labels, markers)` gives one panel per hex, the union of the two.
   - `labels` are the `HexOverlay` labels of the view on screen, so panels exist in every mode that shows labels today, watching and recordings included, where there are no markers.
   - `markers` are every marker that `BuildMarkers.Of` gives, with its text, tip, selected flag and hire flag, **at every zoom** and also while dice chips show. `BuildMarkers.ZoomShown` no longer applies to build panels. An empty list is fine.
   - **Offered** panels are the hexes with a marker, with the marker's text. **Black** panels are the other hexes with a label. `crowded` no longer matters for panels.
   - **The text** is that text after its hammer sign, through `ProductionLabels.AfterSign`, because the sign becomes the panel's icon. A text without the sign keeps all of it.
   - **Bold:** every panel's text is bold cream, by the spec, so the label's `Bold` flag no longer changes the look (decisions log). Record that in map-surface.md.
   - **Dice chips and playback** don't turn a panel black or remove it, as the spec says. They only stop its press (Phase 14).
   - **Hidden** is only where markers and labels are both hidden today, such as a tactical battle. Find those cases by reading `BuildMarkerFeed`, `InspectionLayer` and their callers, and list them in a comment.
   - **The production icon's color** (`BuildPanelIcon`): white on offered build panels and black panels, as today; cream on a hire-only panel, whose teal would vanish on the teal fill (decisions log).
   - **A selected offered panel** gets a lighter face and a cream border (decisions log). Give the lighter face as a factor, for example lightened by 0.2.
   - **`BuildMarkers.ZoomShown`** stays for `BattleEntry`. Rename it or move it to a battle-entry type, since build panels no longer use it, and fix its comment.
3. **Tests** (`BuildPanelsTests`):
   - a held build hex with a marker gives one offered panel;
   - a hire-only hex gives an offered hire panel;
   - another side's hex with T on gives a black panel;
   - no hex has two panels;
   - no markers, as for a watcher or a recording, gives black panels for every label;
   - the selected flag;
   - the icon color;
   - the text has no hammer sign.
   - Update `BuildMarkersTests` where `ZoomShown` moved.
   Run the tests whose names contain `BuildPanel`, `BuildMarker` and `ProductionLabel`.

---

## Phase 14: Build Panels in the World, Their Presses, Names and Glyphs

**Who feeds the layer.** It belongs to the map, like `InspectionLayer`, and not to the match's chrome: `MapInspection` hands it the same overlays it gives `InspectionLayer`, so `ReplayScreen`, the turn-history playback and a watched match keep their production panels. A live match also hands it the markers from `BuildHost`. It rebuilds when either changes.

1. **`BuildPanelLayer`** (`AgentWars.Godot/Terrain/BuildPanelLayer.cs`) draws the panels as 3D objects in the terrain columns, pooled:
   - **The board:** a thin slab with slightly rounded corners, leaned 28 degrees, its face filled with the player's side color or `#141414`, with a `#0B0F12` border of 4% of its height. Build it as one mesh with the face, or as the slab plus a face quad.
   - **Posts:** two posts in `#2B2F33` from below the ground up into the back of the board. Make them long enough for slopes.
   - **Content:** the icon and the text as shaded `Label3D`s on the face. The text is left-aligned to the right of the icon, cream, bold, its capitals 40% of the board's height, and shrinks to fit when long. The icon is a little under half the board's height.
   - **Shadows:** the board and posts cast the sun's shadow and get no ground shadow.
   - **Turning:** each frame, or when the camera turns, every panel is placed and turned by `PanelGeometry.Place` for the camera's yaw.
   - Shared meshes and cached materials keep the cost down. Measure.
2. **Presses** keep today's path, so Shift, tips and `KeepsOpenAt` still work:
   - `BuildMarkerLayer` keeps one invisible button per offered panel: no drawn text, empty style boxes, the tip, and still in `ButtonFloor.FreeGroup` so it can be small. Keep the marker's text readable on the button (node metadata, or a text drawn fully clear), because `EconomyDocShots` picks its hex by that number.
   - A button is hidden while dice chips show, as markers are today, and a press during playback is still ignored by `BuildHost`.
   - Use the same wrapped copy of the hex for the corners as for the drawn panel.
   - The build popup, also from a Build tab card, opens at the pressed or shown panel's face, not at the hex center, which is now under the piece.
   - Each frame the button covers the bounding box of the face's four projected corners (`PanelGeometry.FaceCorners` through the camera).
   - `BuildMarkerButton._HasPoint` accepts a point only inside the projected face quad, only when no piece is nearer along that pixel's ray (`UnitLayer.PickPiece` distance against the face's depth), and only when no nearer panel, black ones included, covers the pixel. Panels of neighboring hexes can overlap, and Godot would otherwise give the press to the later button.
   - **Remove `CoinMask`** and `CoinNodes`.
   - The pressed flag, hover tips and `HoldsPoint` stay.
   - **Pan and zoom** (decisions log): the buttons now cover held hexes at every zoom, so a drag and the wheel must still pan and zoom the map when they start over a panel, at the wide view and the close view. Read how today's markers pass drags and the wheel on, keep that, and check it by hand in the "Try" stage.
3. **Place names:** send each panel's projected bounding box, black panels included, from the panel layer into `ReservedBoxes`, with the markers' limit on how often boxes are sent. `BoxesChanged` on the chrome would miss the replay screen. Remove the production label boxes from `InspectionLayer`'s reserved boxes.
4. **Remove the old drawing:**
   - **`InspectionLayer`:** remove the production labels (the label slot and `SetCoveredLabels`). Hex codes and status icons stay.
   - **`BuildMarkerLayer`:** remove the old button look, `Lowered`, `BandShare` and the zoom hide (`BuildMarkerFeed`).
   - `PlayedMatch`'s `Markers.Lowered` goes.
5. **Glyphs:** `InfraLayer` lays out a hex's airport and seaport glyphs on the far side when the hex shows a panel. A glyph's place then depends on the camera's yaw, so re-lay those hexes when the yaw changes.
6. **A battle** shows no build panels. Check that the layer is absent or empty there.
7. Build, run `python tools/check_scene.py`, run `dotnet test AgentWars.Guardrails.Tests`, and run the Phase 10 and 13 tests.
8. **Pictures and measurements:**
   - a recording and a watched match, which must still show production panels;
   - a dense city and a forest hex with a panel, at turns 0 and 90. The panel stands where terrain models stand, so report how much of a face they hide, and don't change the owner's dimensions;
   - a close, a middle and the widest view of Western Europe with T on and off;
   - `turn=90`;
   - a hex with an airport and a panel.
   - Check acceptance checks 15 to 19 and 21 by eye.
   - Measure the four views again on both maps and compare with Phase 11's numbers. Every frame stays under its limit. If one doesn't, cut the panels' cost first: fewer draw calls through shared meshes, or a `MultiMesh` for boards and posts.
   - Write both tables in your report.

### Documents

- **`doc/ux/build-popup.md`:** markers become panels at every zoom; the clickable and black fills; selected and hire looks; Shift.
- **`doc/ux/map-surface.md`:** Hex Codes, Production Labels and Status Icons; What Shows at Each Zoom; "Labels and the T Key"; the glyph move; names.
- **`doc/ux/map-overlays.md`:** where it describes markers or labels.
- **`doc/how-to-play.md`:** lines 107, 136, 252, 257, 259 and 312 say that build markers appear when you zoom in. Panels now show and take presses at every zoom. The battle magnifier still needs the zoom, so line 312 must say so without the build markers.
- **The deviation entries:** replace them with the owner's decision on build panels.

---

## Phase 14a: Light the Selected Units' Layers in a Stack

The list's "Light the Selected Units' Layers in a Stack" item, with the owner's answers there.

1. `CalloutOrder` (Presentation/Board) orders the units for the callout and for the layers; `LitLayers` gives one bit per lit layer.
2. `PieceMesh.Band` and `PieceGeometry.Band*` size the band; `UnitPiece.SetLit` places one per lit layer; `UnitLayer.ShowSelection` also takes the unit selection.
3. Tests: `LitLayersTests`. Documents: `map-surface.md`, `stack-callout.md`, `selection-model.md`.

---

## Phase 14b: Each Unit's Bonus Icons in the Stack Callout

The list's "Show Each Unit's Bonus Icons in the Stack Callout" item, with the owner's answers there: tech, terrain, weather after each name, the Bonuses tip's rules and tip, tests and `stack-callout.md`.

---

## Phase 15: The Rule for Terrain Levels and Each Kind's Steps, in Presentation

1. **`AgentWars.Presentation/Surface/HintLevel.cs`:** `public enum HintLevel { Low, Medium, High }`.
2. **`AgentWars.Presentation/Surface/HintLevels.cs`:** `public static IReadOnlyDictionary<TCell, HintLevel> Of<TCell>(IReadOnlySet<TCell> cells, Func<TCell, IEnumerable<TCell>> neighbors) where TCell : notnull`, with `public const int Threshold = 3`.
   - It is two passes over a fixed set, never a search.
   - **Pass 1:** every cell starts Low, and a cell becomes Medium when three or more of its neighbors are in the set. After the start every cell of the set is Low, so a neighbor of the same kind counts whatever level it later reaches (decisions log).
   - **Pass 2:** a cell becomes High when three or more of its neighbors are Medium after pass 1.
   - `neighbors` excludes the cell itself. Use `HexGrid.Disk(cell, 1)` filtered by value, which works for pentagons and at the map's edge.
3. **Steps per kind:** `HintKinds.StepOf(HintKind kind, HintLevel level) -> HintStep(double CountShare, double HeightShare, double WidthShare)`.
   - The low level may be lower and sparser than today, and each kind sets its own steps (the owner's decision).
   - **Suggested start:** Low (0.7 count, 0.8 height), Medium (1.0, 1.25), High (1.3, 1.7).
   - **Blocks** have one block per cell, so their density is their footprint: `WidthShare` 0.85, 1.0, 1.2, with heights rising more, for example 0.8, 1.5, 2.4.
   - **Rubble** has one step everywhere.
   - **The bounds** (tested):
     - every kind's tallest model at High, `SizeOf(kind).High × HeightShare(kind) × step height`, stays under `PieceGeometry.Lift − 1.0` on the world map, so hills off the center don't reach the piece;
     - a battle's tallest block, `SizeOf(Block).High × BattleBlockScale × the tallest cluster height × step height`, stays under `PieceGeometry.Lift − 0.4`. Lower `BattleBlockScale` or the battle block steps until it does, and say so;
     - the High level stays sparse enough for the rule that hints are low and muted, so tree counts at High stay at or under 52.
4. **Denser rubble:** make each heap denser than today's five slabs, for example eight slabs or wider ones, the same on every lost cell. Change `HintMeshes`' rubble and the constants that size it, keeping `RubbleHeightShare` or setting a new one. Rubble keeps where a heap may lie.
5. **Tests:**
   - `HintLevelsTests`:
     - a lone cell stays Low;
     - a line of cells stays Low, because each has at most two neighbors;
     - a filled disk of radius 2 has its center High, its ring of six Medium or High, and its edge cells Low or Medium as the rule gives. Write the exact expected levels;
     - a disk with a hole at its center: the cells around the hole drop by the missing neighbor;
     - a cell at the map's edge, where the neighbors outside the set don't count;
     - a pentagon with its five neighbors.
   - **A city's urban cells:** a block of tactical cells (a disk of radius 3 at the tactical resolution, inside and across a strategic hex) whose inner cells reach Medium and High while its edge cells stay Low. That is the owner's clarification (decisions log).
   - `HintKindsTests`: replace `HintsAreLowAndSizedSanely` and `ABattlesBlockStaysUnderTheCoins` with the bounds above against `PieceGeometry.Lift`; steps rise from Low to High for every kind but rubble; rubble has one step.
   - Run the tests whose names contain `HintLevels` and `HintKinds`.

---

## Phase 16: Terrain Levels on the World Map and in Battles

Measure the four views of both maps before you start, as under Pictures and Measurements.

1. **`HintSpot`** gains `double Height = 1.0` and `double Width = 1.0`, with a comment: the level's height and footprint factors.
2. **`HintPlacement.Place`** takes the count from the step, `Math.Round(perHex × CountShare)`, and gives each spot the step's height.
   - Keep the hash text, so trees stay where they were. `TreesStayWhereTheyWere` changes only its expected counts, never its expected positions.
   - Update `PlacementTests` and `HintPlacementTests`.
3. **The world map's hints** (`HintLayer.Hide`, built in `MapLoader`):
   - the levels come from `HintLevels.Of` over the strategic hexes whose terrain class gives that kind, worked out once when the map loads, on the worker;
   - the neighbors are strategic hexes of the map that hold the same hint kind;
   - desert's dunes and rocks share their hexes, so they get the same level.
4. **A battle's hints** (`AgentWars.Godot/Terrain/BattleLoader.cs`): levels on tactical cells by the same rule, counted from the whole map's tactical terrain (`map.TacticalCells`) and not only the battle's cells, so an edge cell of the battle keeps its neighbors outside it (the owner's rule). Count over the battle's cells widened by two rings, which is enough for the two passes.
5. **Blocks on the world map:**
   - `UrbanSpots.Prepare` works out one level for each urban tactical cell from start data, over the set of every urban tactical cell of the map: standing or later lost, named, airport or seaport. Neighbors are tactical cells, across strategic hex borders.
   - `Standing` and `Fallen` keep the cell's level, so heights vary inside a city, its middle cells taller and its edge cells lower (the owner's clarification).
   - A lost cell never changes the levels of the cells around it, because the levels come from start data. Rubble ignores the level.
6. **Blocks in a battle:**
   - A battle cell takes the same level as that urban cell on the world map: both come from one function over the map's urban tactical cells, not over the battle view's cells. A battle's city keeps its levels as cells fall.
   - `BattleCityCluster.Of` scales each block's height by the step, and may scale its width by `WidthShare`.
7. **`HintLayer.Place`** scales the instance by `spot.Width` across and `spot.Height` up:
   - Block and Rubble: `(blockWidth × Width, Scale × Height, blockWidth × Width)`;
   - the others: `(Scale, Scale × Height, Scale)`.
   Raise each group's `CustomAabb` to fit the tallest instance.
8. **Fog of war** (decisions log, the owner's answer). The levels count the whole map's terrain and urban cells once, from the start, fog or not, so they never change during a match.
   - Never feed exploration, the seat's view or lost cells into `HintLevels.Of`.
   - This leaks a little: an explored hex at the edge of what a seat has seen can stand at Medium or High because of unexplored neighbors of its kind. The owner accepts that, because terrain is fixed and already in every map pack, and the relief and water of unexplored hexes already show.
9. **Should levels go in the terrain pipeline?** No (decisions log), unless the measure shows loading a map got noticeably slower. If computing the levels when the map loads adds more than 200 ms on the global map (time it in the load log), stop and report rather than change the pipeline.
10. Build, run `python tools/check_scene.py`, and run the tests whose names contain `Hint`, `Placement`, `UrbanSpots`, `BattleGround` and `BattleCityCluster`.
11. **Pictures and measurements:**
    - a close and a middle picture of a large forest, a desert and a city on the global map and Western Europe;
    - a battle on an urban hex (`battle=<cell>` in the map proof);
    - measure the four views of both maps again, and check that every frame stays under its limit.
    Write both tables in your report.

### Documents

- **`doc/ux/map-surface.md`:**
  - the hint table: each kind's low, medium and high counts and heights;
  - the urban paragraphs at lines 31 and 141: levels on urban cells, counted from the start, and rubble denser at one level;
  - line 185: nothing stands where a piece could be;
  - add the levels as a user decision under Known Deviations, with the fog rule: levels come from the whole map at the start, so an explored hex at the edge of what a seat has seen can show that its unexplored neighbors share its kind, which the owner accepts because terrain is fixed and already in every map pack, and the relief and water of unexplored hexes already show.
- **`doc/architecture-v1.md`:** the new measurement rows, if it keeps such tables.

---

## Phase 17: The Edge Data of the Terrain Models, in Presentation

1. Move the mesh data of the models that get lines (Block, Rubble, Rock, Dune, IceFloe) into Presentation if it isn't there already, so it can be tested: `AgentWars.Presentation/Surface/HintMeshData.cs`. `HintMeshes` keeps only the conversion to `ArrayMesh`.
2. **`AgentWars.Presentation/Surface/HintEdges.cs`:**
   - **Real edges:** for each triangle, mark which of its three edges are real. A real edge is one whose neighbor triangle across it is not coplanar, or which has no neighbor. A quad's diagonal is not real.
   - **Line brightness:** for each real edge, the share of the model's color it draws in:
     - half the darker of its two faces;
     - half its own face where there is no neighbor, which covers an edge on the ground or a silhouette.
   - **Face brightness:** the model's color before the sun lights it, with a side at `side_shade` 0.5 of a top. So a top's outline is 0.5, a top-to-side or side-to-side edge 0.25 (decisions log).
   - **The side test:** a face is a side by the shader's own rule (`1 - smoothstep(0.45, 0.65, |n.y|)`). Put that rule in one Presentation function, used by the shader through a constant comment and by these tests.
   - **The vertex data:**
     - per vertex, a barycentric coordinate (1,0,0), (0,1,0) or (0,0,1) in `CUSTOM0.xyz`;
     - per triangle, the three edges' flags and brightness, packed for the shader, for example `CUSTOM1` = each edge's brightness, 0 when not real.
3. **Tests** (`HintEdgesTests`):
   - a block's ten triangles give its eight top-and-side edges and four ground edges, and no diagonal;
   - top-to-side is 0.25 and a top's open edge is 0.5;
   - rubble slabs give twelve edges each;
   - a dune's ridge is real;
   - every brightness is 0, 0.25 or 0.5.
   Run them.

---

## Phase 18: Hairlines on the Terrain Models

Measure the four views of both maps before you start.

1. **`HintMeshes.ToMesh`** writes the two custom arrays for the five kinds, with the custom format flags of `AddSurfaceFromArrays`. Trees, grass and reeds get none.
2. **A shader for the five kinds**, `hint_lined.gdshader` or a define in `hint.gdshader`:
   - **Width:** a line about 1 px wide on the screen at every zoom. Each face draws its side of an edge by the screen distance to that edge: `barycentric / fwidth(barycentric)`, with half a pixel of smoothing.
   - **Color:** the model's color × the edge's brightness, under the same sun, shadows and haze as the face.
   - **Seen from both sides:** an edge between two visible faces is drawn by both. Tune the per-face width (start at 0.6 px) so a crease reads as about 1 px and a silhouette stays visible, and check by eye.
   - **Fading:** fade the lines out as a model gets small on the screen. Take its size in pixels from `fwidth` of the model-space position or from the instance scale and depth. Fade from 12 px to 6 px of the model's height on screen, and tune by eye.
   - Register it for the haze as `HintLayer` does.
   - Start the file with the three-line header comment.
3. **Switches:** none of their own (decisions log). The Terrain hints and Urban blocks and rubble switches hide the lines with their models. Pieces and panels get no lines.
4. **A battle** uses the same `HintLayer`, so it gets them too. Check its larger blocks.
5. Build, and run `python tools/check_scene.py`, which must show no shader error.
6. **Pictures and measurements:**
   - a close, a middle and the widest view of a city, a desert and an arctic coast;
   - a battle on an urban hex;
   - measure the four views of both maps again, and keep every frame under its limit.
   Write the tables in your report.

### Documents

- **`doc/ux/map-surface.md`:** the Known Deviation "3D models have dark sides" adds the hairlines, the owner's rule on brightness, the width, and the fade.
- **`doc/ux/settings.md`:** only if a switch's description changes.

---

## Phase 18a: Evergreen Trees Outside the Tropics and Deciduous Trees Inside

1. **Presentation.** `ForestTrees` decides, from each forest tactical cell's center latitude against 23.44°, which strategic hexes are deciduous (a straddling hex is deciduous throughout). `DeciduousTreeMesh` holds the round crown and the darker trunk. `HintKind.DeciduousTree` takes a tree's size, steps and color.
2. **Godot.** The loaders give `HintGround` the deciduous cells, and `HintLayer` draws a tree there with the deciduous model, in the places an evergreen would take.
3. **Tests** for the rule (each side, a straddling hex, the southern hemisphere), the mesh and the hint table.
4. **Measure** the four views of both maps before and after, and look at a tropical forest, a northern forest and a tropical battle.
5. **Documents:** `doc/ux/map-surface.md` and `doc/architecture-v1.md`. Phase 19 retakes the pictures that show forests.

---

## Phase 19: The Documentation Pictures and a Last Pass Over the Documents

1. Run `python -m tools.doc_shots --scratch <folder outside the repository> --list`. Then take every picture that shows the map, a piece, a build panel, a panel's corners, the minimap or a symbol:
   - in practice all of `tools/doc_shots/shots.json` but the charts of time and tokens, which `tools.doc_charts` makes;
   - the `token-*.png` pictures included;
   - `ranged-attack-2`, `missile-launch` and `air-strike` for the wider lines.
   Use `--output` into the scratch folder first, look at each, and then copy the good ones into `doc/media`.
2. Run `python -m unittest tools.tests.test_doc_shots tools.tests.test_doc_media`.
3. Read the spec's acceptance checks once more against the pictures, and write each check's result in your report.
4. Search `doc/`, `README.md` and AGENTS.md for every value, name and path changed in this plan, and fix what is left:
   - `coin`, `CoinStack`, `TokenStem`, `TokenPlacement.Hover`, `6.6`;
   - `rims`, `symbols`, `SymbolRelief`, `ZoomShown`, `CoinMask`, `production label`;
   - `2 px` corners, `8 px` legend, `AiWaitSeconds`;
   - `marker`, `zoom in` and `token`, in `doc/how-to-play.md` above all.
   Where "coin" names a piece in the documents, call it a piece.
5. Run `dotnet test AgentWars.Guardrails.Tests`.

---

## The Last Run

The run that commits, pushes and opens the pull request does these things:

- **Archive with the plan.** It moves the list, the spec and its media folder, with this plan and the decisions log, into `.spec/completed/2026-12/`, keeping their names, so the spec's links to its media folder still work. Keep the folder's files as they are. The list's name doesn't collide with the earlier `2026-12-25-…` lists.
- **Scan before committing.** It runs the history scan's rules on the spec's media folder (the mockup source and the C2PA blocks in the pictures and symbols) before it commits, and adds reviewed lines to `tools/history_scan/allowed.tsv` for findings that are content credentials.
- **Commit.** It commits the archive.
