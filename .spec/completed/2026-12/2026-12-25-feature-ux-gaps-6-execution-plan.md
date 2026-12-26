# Execution Plan: A Beveled Splash Logo, Clearer Screens, Thinner Order Lines and Air Losses Where They Happen

This plan builds the eleven items of [2026-12-25-feature-ux-gaps-6-build-feature-changes.md](2026-12-25-feature-ux-gaps-6-build-feature-changes.md), in its order:

1. The splash logo's front edges get a bevel.
2. `panel=lobby-options` opens the lobby's Game Options and saves its picture.
3. The splash bar keeps moving, and the opening window shows no black strips.
4. The title screen's version line stays clear of Quit.
5. The Game Options popover is laid out like the Settings Match tab.
6. New games start with AI-only battles on Default.
7. The Settings dialog's This computer tab is renamed Settings.
8. The flag lines up with the arrow in the AI message lines, and the arrow is bold.
9. The order and attack lines are half as wide.
10. The turn toast takes the message window's type and spacing.
11. An air unit's loss plays where it was destroyed.

Read the decisions log first: [2026-12-25-feature-ux-gaps-6-decisions.md](2026-12-25-feature-ux-gaps-6-decisions.md). Its **User** rows bind you. The **Agent** rows are the planner's calls, and the phases follow them. When you make a call of your own, add a row as your run's prompt says.

The phases run in the order of the table. Each one ends at a state that builds, passes its targeted tests, updates its documents and can be committed on its own. Commit only when your run's prompt allows it (rule 11).

| Phase | What it delivers | Needs |
|---|---|---|
| 1 | The splash ring's front chamfer | None |
| 2 | The splash letters as a chamfered mesh of their own | 1 |
| 3 | `panel=lobby-options` opens the lobby's Game Options | None |
| 4 | The splash bar moves through the end of the load | None |
| 5 | The opening window without black strips | 4 |
| 6 | The title screen's column and footer never overlap | None |
| 7 | The Game Options popover and the Match tab in one section shape | 3 |
| 8 | New games start on Default for AI-only battles | 7 |
| 9 | The This computer tab reads Settings | None |
| 10 | The arrow, flag and text of a message line centred, and the arrow bold | None |
| 11 | Order and attack lines half as wide | None |
| 12 | The turn toast's type and spacing | 10 |
| 13 | An air unit's wreck on the hex where it was destroyed | None |

Phase 5 follows Phase 4 because both change how the client starts, and their measurements share one log. Phase 7 needs Phase 3 to take the lobby's picture. Phase 8 changes what the Game Options pictures of Phase 7 show, so it comes after them. Phase 12 uses the type constants that Phase 10 adds.

## Before You Start

### Read These

1. `AGENTS.md` and every rule in `.cursor/rules/`. These rules matter most in this plan:
   - **02:** logging. A new measurement line is one Debug or Information line in the style of the lines around it.
   - **04:** orienting comments. Every new type and member gets Purpose, When to use, Expected outcome and Exceptions, as the code around it does.
   - **06:** one copy of shared code. Phase 7 merges two section builders, and Phases 10 and 12 share one set of type constants.
   - **09:** 600 lines is desirable and 1000 is the limit. Count a file before you edit it. `MapLaunchOptions.cs` (582) and `LobbyPreview.cs` (533) are close to 600: add no net line to them, or move code into a new small type.
   - **10:** at most 6 parameters. A positional record's parameters count.
   - **11:** no commits unless your run's prompt allows them.
   - **12:** no plan labels (phase numbers, run numbers, decision numbers) in code, `doc/`, the decisions log or commit messages.
   - **13, 14** and `doc/naming-conventions.md`; **16** for Markdown; **17** for Godot C#.
2. The design rules in `doc/architecture-v1.md`. The Godot project holds no rules: every number and decision that can live in `AgentWars.Presentation` lives there, with tests.
3. `doc/ux-specification.md`, The Interface Matches the Reference. Read the reference at tag `v3.10.3` only, with `git -C ../agent-wars-public show v3.10.3:<path>`. Never read its working tree, and never edit it.
4. The element documents that each phase names. Each phase updates the documents it makes wrong, in the same change.

### What the Planner Found

The change list's notes were written quickly. These are the facts the planner checked, with the places where the notes were wrong. Check each one again before you build on it.

- **The ring.** `HexRingGeometry.Build(double outerRadius, double bandWidth, double depth)` returns `HexRingMesh(Vertices, Normals, Indices)`. Each of the six sides adds four quads through a local `AddFace(normal, corners)`: front (+Z), back (−Z), outer wall and inner wall, with flat normals and no shared vertices. Corners go counter-clockwise seen from the face, and the indices make clockwise triangles, Godot's front. Today that is 24 quads, 96 vertices and 144 indices. `HexRingGeometryTests` asserts those counts, that every vertex lies on the outer or inner radius with |Z| = depth/2, that exactly 24 normals are (0, 0, 1), and that every triangle is clockwise from outside. A chamfer breaks the radius, depth and normal-count assertions, so they change with it.
- **The logo.** `SplashLogo` builds the ring as an `ArrayMesh` from those arrays (`Ring()`), with `OuterRadius = 1.0`, `BandWidth = 0.16` and `RingDepth = 0.18`. The letters are a `TextMesh` "AW" in `res://Assets/Fonts/noto-sans-latin-600-normal.woff2`, `FontSize = 64`, `PixelSize = 0.0105f`, `Depth = 0.14f`, `CurveStep = 0.5f`, moved down by the centre of their box. Ring and letters share one material (`SplashModel.LogoHex`, metallic 0.25, roughness 0.32). The splash plan's decisions keep the font (no switch to a system font), the shared #FFD740 material, the #14141C ground and the letters' size inside the ring.
- **Outlines to meshes already exist.** `AgentWars.Presentation/Symbols/SymbolRelief.cs` turns outlines into a raised mesh with NetTopologySuite (`SymbolRegion.Filled`, `ConstrainedDelaunayTriangulator`), with shells and holes. Phase 2 follows it.
- **There is no splash picture in the documents.** `DocShots` has `splash-screen`, but `tools/doc_shots/shots.json` and `doc/media` have no splash picture. The splash is described in `doc/ux/title-screen.md`, The splash before the screen. There is no `doc/ux/splash-screen.md`.
- **The lobby picture.** `LaunchPanelOpener.CanTry` for `LobbyOptions` waits for a visible `SetupCard` whose form has children, and `TryOpen` only calls `ScrollSetupToEnd`. That method returns false while `MaxValue - Page <= 0`, so when the setup column fits without scrolling it fails every frame until `MapScreenshot` gives up after `PanelFrames = 1800`. Nothing presses the lobby's Game Options button. The button is `GameOptionsButton`, made in `LobbyForces` and moved to the end of the setup form by `NetworkSetupColumn` with the text "Edit game options". It exists only when `view.Controls.CanChangeOptions` (the host player of a match that was not loaded). The popover is a `GameOptionsPopover` named `GameOptions`, added to `NetworkLobbyScreen`, which calls `ForLobby()`. The solo `LobbyScreen` also has a child named `GameOptions`, and it comes first in the tree, so `tree.Root.FindChild("GameOptions", true, false)` finds the wrong one.
- **The splash bar.** `SplashProgress` fills each stage linearly with time up to `MostOfStage = 0.9` of the stage's weight (ReadingMaps 0.08 over 1000 ms, ReadingMapData 0.40 over 4500 ms, BuildingTerrain 0.52 over 6200 ms). There is no easing. `StageOf` reads `LoadSteps`. `MapLoader.Load` reports `ReadingMapData` and `BuildingTerrain`, and logs `Map {0} loaded: map data {1} ms, surface {2} ms, ground and images {3} ms, …`. After that the worker prepares the scene content. On the main thread, `LobbyPreview._Process` calls `FinishLoad`, which sets `LoadStep` to null and calls `Build(loaded)`: lighting, camera, `MapScene.Build`, relief, the weather layer and the camera's setup. No frame draws while that runs. `StartupSplash` logs `Startup splash ended after {0} ms`. `FinishLoad` also calls `_choice.Finished` and `Announce` in the same call, after `Build`, so `TitleBackdrop.IsSettled` is true as soon as it returns, and the splash, a later sibling of the preview, reads Done in that same frame. The cleared step therefore does no harm today. It would if `Build` were split across frames: `StageOf` reads a null step with an unsettled backdrop as `ReadingMapData`, which also stands for the time before the load starts, so a split build needs a step or a stage of its own. The cost of the first frame after `Build` (GPU upload and shader compiles) comes after the splash read Done and before that frame shows, so the bar still shows its old value during it.
- **The window.** `project.godot` has no `[display]` size, so the window opens at Godot's default 1152 by 648 with the boot splash's #14141C ground. `Main.PlaceWindow` returns when headless, sets the minimum of 800 by 600, and skips placement for `screenshot=`, `measure=`, `buildtime=`, a window that isn't windowed, and a size that differs from the standard one (an engine `--resolution`). Otherwise it sets three quarters of the work area through `OpeningWindow.For`. `Main._Ready` already calls `PlaceWindow` before it adds `GameClient`, so the slow work that keeps the grown window from drawing is the screen's own `_Ready` and the frames after it, not work before the placement. `GameClient._Ready` then calls `WindowModes.Start`, which switches the window to a saved Borderless or Full screen choice (`ClientSettings.Current.Window`, Windowed by default) unless the run is `screenshot=`, `measure=` or `buildtime=`, so with such a choice the window changes size a second time. `project.godot` sets no `default_clear_color`, so Godot's default grey (0.3, 0.3, 0.3) shows wherever nothing draws. Two `SubViewport`s set `TransparentBg = true` (`SplashLogo`, `TokenDocShots`), and `TokenDocShots` also uses `BGMode.ClearColor`.
- **The title screen.** The column and footer are built in `TitleScreen._Ready`, not in the constructor. The column is a `VBoxContainer` at (96, 96), at least 420 wide, separation 10: the 13 px tagline, the 56 px name, a 14 px spacer, then one 48 px button for each entry. The footer line is anchored at the bottom left, 96 in and 44 up. `TitleModel.EntriesFor` gives five to eight entries (Continue, New game, Host multiplayer, Join multiplayer, Load game, Watch a recording, Settings, Quit). The reference has no title screen, so the mockup and the port's own document decide it.
- **The two option forms.** The Match tab uses `FormColumns { PairsPerRow = 2, RowGap = 6f, Rules = FormLayoutRules.NarrowLists, WrapChecks = true }`, and its `Part` adds a 1 px `ColorRect` in `ChromeColors.Divider`, a 4 px spacer, the title (11 px, `ChromeTheme.SemiBold`, muted), the pairs and checks, and a closing 4 px spacer. The popover's form is the same without `RowGap`, which defaults to 8. Its `Part` adds an empty row, then `LobbyParts.Rule()` (a 1 px divider), then the same title, with no spacers. Both forms sit under the same theme. A check row's pitch is the check box's height plus the row gap, so the 2 px differences in both kinds of row come from the row gap alone. The section shapes differ more than the rows do: by the code, the Match tab leaves 33 px between a section's last row and the next title and the popover 25 px, so copying the Match tab's shape whole would make the popover about 14 px taller. The owner chose one shared shape without the closing 4 px spacer (23 px, popover about 26 px shorter). The Match tab's page has no separation between its form and its footer buttons, so the last section's closing spacer is also the space above the buttons.
- **AI-only battles.** `LobbyOptions.AiOnlyBattles` starts at `AiOnlyBattles.None`. `LobbyOptions.ToSettings` gives AI-only battles only to an observed match. `LobbyOptions.Opened` makes a fresh set each time the new-game screen opens, so no stored preference holds the mode. The Settings Match tab is built from the running match (`MatchOptionsDraft.Of(MatchSettings)`), not from `LobbyOptions`. A `match=` start builds its model with `LobbyModel.Create` and then `BattleLaunchOptions.Applied`, which returns the model unchanged when no mode was given, and treats `ai-only-battles=none` as not given. The hosted lobby calls `ToMatchSettings(false)` and hides the AI-only lists (`ForLobby`), so hosted matches never have AI-only battles. The Beat limit list is disabled under None and enabled otherwise in both forms (`GameOptionsPopover.SyncBeatLimit`, `MatchTabModel`). `doc/ux/new-game-dialog.md` records, under Known Deviations, an earlier user decision of December 15, 2026 to start at None, and `doc/multiplayer-v1.md` records the same decision in its Tactical Battles section ("Defaults that differ": "the client's default of none is a known difference"). The owner's new list replaces it (see the decisions log). The console (`--ai-only-battles`, default `none`), `tools.play_matrix` (the console with `--ai-only-battles random`) and the `observed-match` input of `tools.doc_shots` (made by the console) don't read `LobbyOptions`.
- **The tab.** `SettingsDialog` sets `_computerTab = TabButton("This computer")`, and its title is also the label "Settings". No test or tool finds the tab by its text. `panel=settings-computer` is parsed in `AgentWars.Presentation/Map/LaunchPanels.cs` and appears in `AGENTS.md` only, not in `tools/doc_shots`. No documentation picture shows the Settings dialog. The reference has no tabbed Settings dialog.
- **The message lines.** `MessageWindow.AddSection` puts the title in a `Label` with `ChromeTheme.Bold` at the theme's 13 px, then one `HBoxContainer` for each line: a `Label` with `MessageSections.Arrow`, a `SeatBadge` and a `ReportBody` from `SpeechText.Words`, each `ShrinkBegin`. The broadcast row has a `Label` with `MessageSections.BroadcastIcon` and the words. The Reports tab draws the same commander words with `SpeechBody.Build`: a badge and the words in each line (no arrow), and the loudspeaker row. The reference writes the arrow as a plain text node before the flag (`commanderMessageTabsUi.ts`), so a bold arrow is a deviation at the owner's request. The chat panel also shows an arrow beside badges (`ChatHistoryView` through `FlagWords`, and `ChatStagedList`'s one-line rows with `ChatTexts.Arrow`), but those are the players' own chat lines, not the commanders' words, and they stay as they are (see the decisions log).
- **The message window's spacing.** The 8 px separation in `MessageWindow._Ready` is the window's outer column, between the tabs and the scroll. The sections sit in `_body`, a `VBoxContainer` with the theme's default separation, so the gap between sections is that default (Godot's is 4 px). Measure it in a picture.
- **The toast.** `MapToast` shows one `ReportBody` through `ShowReport(report, atlas, bulleted: true)`. `ReportBody` sets both font sizes to 12 and `line_separation` to 3, and in the bulleted layout adds a whole blank line before every section but the first. Only `MapToast` uses `bulleted: true`. The Reports tab calls `ShowReport` without it.
- **The order lines.** The constants are in `AgentWars.Godot/Terrain/OrderLineLook.cs`: `CoreHalfWidth = 0.45`, `CasingHalfWidth = 0.8`, private `ArrowLength = 2.2` and `ArrowHalfWidth = 1.2`, `Dashed = (2.4, 1.8)`, `Dotted = (0.7, 1.3)`, `FlowSpeed = 3`. `OrderLayer` and `PlaybackLayer` use them. `SightLayer` passes `OrderLineLook.CoreHalfWidth` and `CasingHalfWidth` to `SightMesh.Build`, and `SightMeshTests` uses the literals 0.45 and 0.8. `LineMotion` derives its speeds from `FlowSpeed`. Both maps use the same world units (a hex is about 10 units), so one change covers `MatchMap` and `BattleMap`. The widths are documented in `doc/ux/map-overlays.md` (the table of shares of a hex, and the Known Deviation about widths), not in `map-surface.md`. The reference draws a 2.5 px core with 1.5 px of casing on each side and a 10 px arrowhead, at every zoom.
- **The air losses.** `UnitTrack.WreckAt` places the wreck on the last cell of the track's path just before `_phase.LossEnd(loss.Stage)`, and never reads `loss.Cell`. Each `PlaybackLoss` carries the cell where the host recorded the loss (`UnitLoss.Cell`). A strike's track glides to `flight.To` and stands there until `AirReturnStart`, which is the Air stage's loss end, and `PlaybackWreckTests.AnAirUnitLostOverItsTargetWrecksThere` asserts a wreck at the target for a hand-built flight. So the change list's guess, that the path never reaches the target, holds only when the track has no flight. The cases where it has none include an enemy flight whose origin the seat didn't see (`TurnPlaybacks.Flights` sets its unit to null), and an air unit's ranged attack, which is a shot and not a flight, and which return fire (`RangedFire`, `LossCause.ReturnFire`) destroys on its own hex. The reference records a striker lost to anti-air at the target (`airStrikeResolution.ts`, `removedAtH3Index: targetH3Index`). Tactical battles go through the same `PlaybackScript`, `UnitTrack` and `WreckLayer` (`BattlePlayer`, `BeatScript`).

### Commands

Run these from the repository root in PowerShell:

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
Remove-Item Env:AGENT_WARS_OPENROUTER_KEY -ErrorAction SilentlyContinue
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~<name>"
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~<name>"
dotnet test AgentWars.Guardrails.Tests
python tools/check_scene.py
```

- **Build.** `dotnet build` builds the whole solution, the Godot project included. It must end with no warnings. Confirm that it succeeded before you trust a test command.
- **A locked test program.** If a build fails to copy a test program (MSB3021), build and test with `-p:BaseOutputPath=bin/alt/`. Leave the process that holds the lock alone.
- **Targeted tests only.** Each phase names its tests. Run no full suite, no `TwoProcess` test, no baseline and no smoke test. The final review stage runs everything.
- **Guardrails.** Run `dotnet test AgentWars.Guardrails.Tests` in every phase that adds a file. It checks names, comments, uid files, line endings and notices.
- **The scene check.** Run `python tools/check_scene.py` in every phase that changes `AgentWars.Godot`. It sets scratch user folders by itself.
- **A new `.cs` file under `AgentWars.Godot`** needs its `.cs.uid`:
  1. Build.
  2. Run `& $env:GODOT_PATH --headless --path AgentWars.Godot --import` with `APPDATA` and `LOCALAPPDATA` set to new folders under your scratch folder.
  3. Keep the new `.cs.uid`.
  4. Undo Godot's other rewrites with `git checkout -- AgentWars.Godot/Assets`.
- **Known failures.** Tests that already fail on main are listed in `.spec/known-test-failures.md`.
- **Line endings.** Keep each file's line endings. No tracked text file may use CR line endings alone.
- **Scratch folders.** Every client run sets `APPDATA` and `LOCALAPPDATA` to a new pair of folders under your scratch folder. Never use the user's own profile, match files, a model or a key, and never use the godot-run or godot-scene MCP servers, which run on the user's real profile. Stop only the programs you started, by their ID, and wait for each to end before you report.
- **The owner's logo picture** is outside the repository. Never copy it in, and never write its path into any file in the repository.

### How to Test Godot Code

Godot types can't be unit tested here. Put every number and decision in a Presentation type (a mesh, an offset, a layout, a width, a cell) and test that. The Godot class only applies what the Presentation type says.

### Pictures

The pictures, recordings and timed starts that a phase names are the measurements its item asks for ("measure first", "check pictures at …"), not smoke tests, so they belong to the phase. Take no other run of the client in an implementation phase: the "Try the feature" stage compares the whole feature, and the final stage runs every suite.

Several phases check a layout with pictures saved into your scratch folder, never into `doc/media`, unless the phase says to update a documentation picture. Take only the pictures the phase names: a "before" picture once and an "after" picture once for each round of fixes. A run that fails is reported with its output. Don't retry it in a loop. Pass the size before `--`:

```powershell
$env:APPDATA = "$SCRATCH\appdata-1"; $env:LOCALAPPDATA = "$SCRATCH\local-1"
& $env:GODOT_PATH --resolution 1920x1080 --path AgentWars.Godot -- docshot=splash-screen screenshot=$SCRATCH\splash-before.png
```

The `panel=` and `docshot=` names are in AGENTS.md (Running the Map) and `AgentWars.Presentation/Map/DocShots.cs`. To make documentation pictures, use `python -m tools.doc_shots --scratch <folder> --only <file>[,<file>]`, with a scratch folder outside the repository (`tools/doc_shots/README.md`).

### Do Not Touch

- The rules of the game. `AgentWars.Core` keeps its behavior. Phase 13 changes only where the client draws a wreck.
- The match file format, and the rule that a stored match with no AI-only battles value loads as None (`AiOnlyBattleModes.FromStored`).
- The splash's colours, lights, ground and the letters' size inside the ring.
- The reference clone, `reference/`, `F:\Data`, and anything in the user's Documents folder.

---

## Phase 1: The Splash Ring's Front Chamfer

The ring's front edges, outer and inner, get a narrow 45° bevel.

### Presentation

In `AgentWars.Presentation/Splash/HexRingGeometry.cs`:

- Add a fourth parameter, `double chamfer`, to `Build`. It is the bevel's width in the ring's plane and its depth along Z, the same number for both, so the bevel is at 45°.
- Refuse a chamfer below 0, and one that leaves no front face or no wall: `2 * chamfer >= bandWidth` (measured flat to flat) or `chamfer >= depth`. Throw `ArgumentOutOfRangeException` as the other checks do. A chamfer of 0 gives today's mesh exactly.
- For each side, build six quads:
  - the front face, between the outer edge moved in by `chamfer` and the inner edge moved out by `chamfer`, at Z = +depth/2;
  - the outer bevel, from the outer edge at Z = depth/2 − chamfer to the moved-in edge at Z = +depth/2, with the normal halfway between the outer wall's normal and +Z (normalised);
  - the inner bevel, the same on the inner edge;
  - the outer wall and the inner wall, from Z = −depth/2 to depth/2 − chamfer;
  - the back face, unchanged.
- "Moved in by `chamfer`" is perpendicular to the edge. At a corner of the hexagon that moves the corner's radius by `chamfer / cos(30°)`. Write it as a small private function with a comment, and keep the pointy-top corners (`FirstCorner = 90`).
- Keep the winding: every quad's corners counter-clockwise seen from outside, through `AddFace`.
- The counts become 36 quads, 144 vertices and 216 indices. Update the doc comment that states the counts.

Add a constant for the chamfer, `ChamferWidth = 0.025`, where `SplashLogo`'s other sizes are, and pass it. If the picture shows that the bevel is too narrow or too wide to catch the light, change only this number, once, and log it as a decision.

### Tests

Update `AgentWars.Presentation.Tests/Splash/HexRingGeometryTests.cs`:

- The counts are (144, 144, 216), every index is in range and every normal has length 1.
- With the chamfer, every vertex lies on one of four radii (outer, outer moved in, inner, inner moved out, each as a corner radius), and every Z is ±depth/2 or depth/2 − chamfer.
- Exactly 24 normals are (0, 0, 1) on the front and 24 are (0, 0, −1) on the back.
- Every bevel normal has a Z of `√2 / 2` within 1e-9.
- Every triangle is clockwise from outside, as today.
- A chamfer of 0 gives the same vertices as before (keep a test that pins today's ring).
- The refused sizes include a negative chamfer, a chamfer of half the band, and a chamfer equal to the depth.

### Godot

`SplashLogo.Ring()` passes the new argument. Nothing else changes.

### Check

Take `docshot=splash-screen` at 1920 by 1080 before and after. In the after picture, the side light should show a lit strip along the front edges of the ring. Look at the picture; describe in your report what changed.

### Documents

`doc/ux/title-screen.md`, The splash before the screen: the ring has beveled front edges. Add nothing to Known Deviations: the reference has no splash.

**Tests:** `HexRingGeometryTests`, build, `python tools/check_scene.py`, and the two pictures.

---

## Phase 2: The Splash Letters as a Chamfered Mesh

The letters become a mesh of their own with the same bevel on their front edges. If that can't be made valid, the letters stay a `TextMesh` and the phase reports it (see the decisions log).

### What the Godot Layer Reads

Add `AgentWars.Godot/Chrome/LogoGlyphs.cs`, which reads the outlines of "AW" from the font:

- Load the font as today (`GD.Load<FontFile>(FontPath)`), shape "AW" at `FontSize = 64` through `TextServerManager.GetPrimaryInterface()` (`CreateShapedText`, `ShapedTextAddString` with the font's RIDs from `GetRids()`, `ShapedTextGetGlyphs`), and for each glyph read `FontGetGlyphContours(fontRid, size, glyphIndex)` with the `font_rid` that the glyph's own dictionary names, so a fallback font would still give the right outline.
- The contours come back as a dictionary with `points` (each a `Vector3` with X, Y and a point type in Z: on the curve, a conic control point, or a cubic control point), `contours` (the index of each contour's last point) and `orientation`. Check these keys and the point type values against the Godot 4.7 documentation for `TextServer.font_get_glyph_contours`, and write them in the comment.
- Turn them into plain Presentation records: for each contour, the list of points with their type, moved by the glyph's offset and advance along the line and scaled by `PixelSize`. Flip Y so that up is +Y, as the mesh uses.
- Free the shaped text.
- Declare every `Godot.Collections` array or dictionary that goes into or comes out of these calls with `using var`, such as the font's RIDs (rule 17; `GodotCollectionLifetimeTests` checks what is passed).

This file holds no rule. It only reads the font.

### Presentation

Add these under `AgentWars.Presentation/Splash/`, each with tests:

- `GlyphContour.cs`: a record of one contour's points, each `(double X, double Y, GlyphPointKind Kind)`, and the enum `GlyphPointKind { OnCurve, Conic, Cubic }`.
- `GlyphFlattening.cs`: `public static ImmutableArray<(double X, double Y)> Flatten(GlyphContour contour, double tolerance)`. It turns the conic (quadratic) and cubic curves into straight segments, with implied on-curve points between two conic points as TrueType defines them, and drops repeated points. Tests: a square of on-curve points stays four points, a conic arc gives points on the curve within the tolerance, two conic points in a row get their implied midpoint, and a closed contour has no repeated last point.
- `ChamferedLetters.cs`: `public static HexRingMesh Build(ImmutableArray<ImmutableArray<(double X, double Y)>> rings, double depth, double chamfer)`. Use `HexRingMesh` for the result (rename it to a neutral name such as `LogoMesh` if it reads oddly, and update its users), so the Godot side builds both meshes the same way.
  - Make the region by calling `SymbolRegion.Filled` itself, with the flattened contours in a `SymbolOutline` (its `Contours` are already lists of `(X, Y)`), so the A's counter becomes a hole. It fills by the nonzero rule, which is the rule of these TrueType outlines. Don't write a second copy of the noding and winding code (rule 06). If `SymbolOutline`'s name or view box reads oddly for letters, say so in a comment rather than copying the type. Check `IsValid`.
  - The front face is the region shrunk by `chamfer` with `Buffer(-chamfer)` (mitred joins with a mitre limit, so the letters' corners stay sharp), at Z = +depth/2, triangulated with `ConstrainedDelaunayTriangulator` as `SymbolRelief` does.
  - The back face is the whole region at Z = −depth/2.
  - The walls run around every ring of the whole region from Z = −depth/2 to depth/2 − chamfer.
  - The bevel joins each ring of the whole region at Z = depth/2 − chamfer to the matching ring of the shrunk region at Z = +depth/2. The buffer doesn't keep the order of the rings, so match each shrunk ring to the whole ring nearest to it (every point of a matching shrunk ring lies within about `chamfer · √2` of it), and throw when a ring has no match or two. The two rings don't have the same points, so build the bevel by walking both rings together: start at the shrunk ring's point nearest to the whole ring's first point, and at each step advance along the ring whose next point is nearer, adding one triangle each time. Write that as its own small function with its own tests.
  - Normals are flat per triangle, pointing out, and every triangle is clockwise from outside, as the ring's are.
  - Throw `InvalidOperationException` with a short sentence when the shrunk region is empty or invalid, or has a different number of rings than the whole region, because then the bevel can't be joined.
- Tests (`ChamferedLettersTests`): a square ring gives a mesh whose front is the square shrunk by the chamfer, whose bevel normals have a Z of about `√2 / 2`, and whose triangles are all clockwise from outside; a square with a square hole keeps the hole in front and back; a chamfer of 0 gives a plain prism; a chamfer wider than half the narrowest stroke throws.

### Godot

In `SplashLogo`:

- Build the letters from `LogoGlyphs` → `GlyphFlattening.Flatten` → `ChamferedLetters.Build(rings, 0.14, ChamferWidth)`, into an `ArrayMesh` with the shared material, the same way `Ring()` builds the ring. Move the mesh down by the centre of its box, as today.
- Put the flattening tolerance in a named constant next to the others (start at 0.002 world units, which is a fraction of a pixel at the splash's size).
- If `ChamferedLetters.Build` throws, or the font gives no contours, log one Warning line ("The splash letters could not be beveled, so they are drawn flat: {reason}") and use today's `TextMesh`. Keep the `TextMesh` code in one small method for that case.
- Before you delete anything, log once at Debug the size of the new mesh's box and of the `TextMesh`'s box, and compare them in the trial. They should match within 2 percent. If they don't, the scale or the offset is wrong: fix it, don't resize the letters.

### Check

Take `docshot=splash-screen` at 1920 by 1080, and compare with Phase 1's after picture. The letters should show the same lit bevel as the ring, the A's counter should be open, and the letters should be the same size and place. Run the client once without `docshot=` (it opens on the title screen with the splash) and read its output for the warning line.

### Documents

`doc/ux/title-screen.md`, The splash before the screen: the letters and the ring have beveled front edges. The Code Entry Points line names the new types.

**Tests:** `GlyphFlatteningTests`, `ChamferedLettersTests`, `HexRingGeometryTests`, build, Guardrails, `python tools/check_scene.py`, and the picture.

---

## Phase 3: The Lobby's Game Options Picture

`panel=lobby-options` with `host=on network=this-computer` opens the lobby's Game Options popover and saves its picture.

### Find the Cause First

Run it once before you change anything, at 1920 by 1080 with scratch folders, and keep the output:

```powershell
& $env:GODOT_PATH --resolution 1920x1080 --path AgentWars.Godot -- host=on network=this-computer panel=lobby-options screenshot=$SCRATCH\lobby-before.png
```

Then add, for this run only, a Debug line in `ScrollSetupToEnd` with the scroll's `MaxValue` and `Page`, and run it again. The planner expects `MaxValue - Page <= 0`: the column fits, so the method fails every frame. Write what you found in your report, and remove the temporary line.

### The Fix

In `AgentWars.Godot/LaunchPanelOpener.cs`:

- `CanTry` for `LobbyOptions` waits for the network lobby's setup form, as today, and also for the `GameOptionsButton` inside the screen named `NetworkLobby`. Find both with a search that starts at that screen, never at the root, because the solo screen's popover has the same name.
- `TryOpen` for `LobbyOptions`:
  1. If the setup form is not visible in the tree, open the setup drawer as today and return false.
  2. Scroll the setup column so that the button shows. When nothing scrolls, there is nothing to do; don't fail.
  3. Press `GameOptionsButton` once, after the screen has settled, as the other panels do (`HasSettled`).
  4. Return true when the `GameOptions` popover inside `NetworkLobby` is visible.
- If the button is missing because the player doesn't hold the options, fail with the existing "could not be opened" text. Don't skip the panel, and don't lengthen `PanelFrames`.
- Keep the button's and screen's names in one place each: use the existing `Name` constants if there are any, or add `public const string` names beside the code that sets them, and use them in both places.

The rules of which panel needs what stay in `AgentWars.Presentation/Map/LaunchPanels.cs`, which needs no change unless the tests show one.

### Check

Take the picture again. It shows the lobby with its Game Options popover open: the forms of the lobby (with `ForLobby`, so no AI-only battles, Beat limit or Auto-start). Take `panel=game-options` too, to confirm that the solo screen's popover still opens.

### Documents

- `AGENTS.md`, the `panel` row of Running the Map: `lobby-options` opens the lobby's Game Options popover, and the picture waits for that popover.
- `doc/ux/network-lobby.md`: if it describes the picture tool, the same.

**Tests:** `MapLaunchOptionsTests`, `DocShotsTests`, build, `python tools/check_scene.py`, and the three pictures.

---

## Phase 4: The Splash Bar Moves Through the End of the Load

### Measure First

Start the client on its title screen (no options but `matches=` and `--resolution 1920x1080`), with scratch folders, three times. For each run, read the log file in the scratch `LOCALAPPDATA` (`AgentWars/logs`) or the console output for:

- `Map global loaded: map data … ms, surface … ms, ground and images … ms`;
- `Startup splash ended after … ms`.

Add one Debug line of your own, kept for good, at the end of `LobbyPreview.FinishLoad`: `Map preview of {0} built on the main thread in {1} ms`, timed with a `Stopwatch` around `Build(loaded)`. `LobbyPreview.cs` is at 533 lines, so keep the change to a few lines. For this run only, also log the time from the end of `FinishLoad` to the next `_Process` (the first frame's draw), and the time from then to `TitleBackdrop.IsSettled`, and remove those lines after.

Work out from the numbers where the 2.5 seconds go:

- **A stage cap.** If BuildingTerrain runs longer than about 5.6 seconds (0.9 of its expected 6200 ms), the bar sits at its cap while the worker is still busy.
- **The first frame.** `Build` and the first frame after it both hold the bar at its last drawn value.
- **A blocked main thread.** If `Build` or the first frame after it takes most of the 2.5 seconds, the bar can't draw at all.
- More than one can be true.

Write the numbers into **Measurements** at the end of this plan, in a row named "before the fix".

### The Fix

Fix what the numbers show, and log the choice as a decision.

- **For a stage cap.** Replace the linear fill with a curve that never stops: `weight * MostOfStage * (1 - exp(-ms / expected))`, or any curve that rises fast at first and then ever more slowly, never reaches the next stage, and passes the stage's expected time at about two thirds of the stage. A new curve needs no change to `StageOf`. Update `SplashProgressTests`: a stage still stays below the next one (`AStageStaysBelowTheNextOne`), the fraction rises at every later time, including well past the expected time, and it starts at the stage's weight.
- **For a blocked main thread.** Split the work of `LobbyPreview.Build` across frames, so that a frame draws between its steps:
  - Make the steps a list in order (lighting, camera, `MapScene.Build`, relief, weather layer, camera setup), and run one step each frame from `_Process`, keeping the order and the end state the same. The backdrop is settled only after the last step, so the splash's Done comes after it as today.
  - Measure each step with the same Debug line. If one step alone takes more than 500 ms and is `MapScene.Build`, look one level inside it: its calls (`TerrainView.Build`, the coastline, the picker, the look layer, the hints) may run one each frame in the same way, as long as their order and end state stay the same and no other caller of `MapScene.Build` changes. Don't split the inside of one mesh build or one GPU upload. If a step that can't be split still takes more than 500 ms, write its time in the report and the decisions log, and leave it.
  - Give the split work a stage of its own that follows BuildingTerrain, whatever the timings show: between steps the step is null and the backdrop isn't settled, which `StageOf` reads as `ReadingMapData`, and the bar would sit still. Add `LoadSteps.DrawingTheMap = "Drawing the map"`, set it in `LobbyPreview` while the steps run, map it to the new stage in `StageOf`, and give it a weight in `SplashProgress`, taken from the measured share. A null step still means that the load has not started. Cover both in `SplashProgressTests`. `LoadingScreen` reads `LoadSteps` too, through `LoadSteps.Fraction`, which gives null for a step that its kind's list doesn't have. Check that the regional loading screen still moves and isn't changed by the new step, and add the step to a kind's list only if that screen loads through the same `Build`.
  - A half-built preview must be safe, because the player can press Start, change the map or leave while it builds:
    - Set `_loaded` and call `_choice.Finished(id)` before the first step, so that `Take` hands the loaded map to a start instead of loading it again.
    - Until the last step has run, `IsDrawn` and `HasDrawn` are false, `Announce` reports the map as not shown and keeps `_root` hidden (`Use` must not show it either), and `ApplyLooks`, `SetRelief` and the camera work in `_Process` do nothing.
    - `FreeScene` drops the pending steps, so `Close`, `Take` and a newer finished load all end the build. A newly chosen map lets the old build run on, hidden, until its own load replaces it.
    - Finishing or dropping a build clears `_step` only while no load runs, so a newer load's step is kept.
    - After the last step, call `ApplyLooks` and `Announce` as `FinishLoad` does today.
  - Put the ordered steps in a small type in `AgentWars.Presentation/Lobby` (add actions, run the next one, tell whether any are left, drop them all), with tests for the order, for dropping and for an empty list. It also keeps `LobbyPreview.cs` under 600 lines (rule 09): move code out rather than add net lines.
- Never hold the bar back to look smooth, and never let it move back (`_shown` stays the largest value).

### Check

Run the three timed starts again and write a row "after the fix" in **Measurements**. The bar must not sit still for more than half a second between its first move and its fade. Watch it once yourself if you can see the screen; otherwise say that you judged it from the numbers.

### Documents

`doc/ux/title-screen.md`, The splash before the screen: the bar keeps moving until the map behind the title screen is drawn. `doc/ux/notifications-and-feedback.md`, Machine Work, if it describes the splash's steps. If you added a step, `doc/architecture-v1.md` where it lists the load steps.

If you split the build, also try it once by hand if you can see the screen: press New game and then Start while the title map is still being drawn, and read the output for errors. Otherwise say that you checked it by reading the code.

**Tests:** `SplashProgressTests`, `LoadStepsTests` (if you added a step), the tests of the build steps (if you split the build), build, Guardrails if you added a file, `python tools/check_scene.py`, and the timed runs.

---

## Phase 5: The Opening Window Without Black Strips

### Measure First

The strips show in the first 0.6 seconds after the window opens, so a screenshot option (which skips the placement) can't show them. Record the screen instead:

- Write a small Python script in your scratch folder that grabs the primary screen with `PIL.ImageGrab` (install Pillow into a scratch virtual environment if it is missing) about 20 times a second for 5 seconds, and saves each frame with its time.
- Start the client on its title screen with scratch folders and no `--resolution`, and start the script at the same moment.
- Look at the frames of the first second. Note how long the window shows at 1152 by 648, and how long the grown window shows black strips.

If the machine has no screen you can grab, say so in the report, make the fix below by reading the code, and log that you couldn't watch it.

Also find the order of the start in the log: add Debug lines with the time since start at the end of `Main.PlaceWindow` and at the start of the first slow work (the read of the installed maps and the backdrop's load). Keep these lines only if they help later readers; otherwise remove them.

### The Fix

In this order, stopping at the first that removes the strips in the recording:

1. **The clear colour.** Set `rendering/environment/defaults/default_clear_color` in `project.godot` to the splash ground, #14141C (`Color(0.0784314, 0.0784314, 0.109804, 1)`, the same value as `boot_splash/bg_color`). A frame that Godot draws at the new size then shows the ground, not Godot's default grey, where nothing covers it. It can't help a part of the window that no frame has drawn yet, so expect it to be needed but not enough. Check that no screen relied on the grey clear colour: the map draws its own sky and ground, but take one `match=western_europe sides=2 battles=off` picture and one `docshot=token-infantry` picture (a transparent `SubViewport` with `BGMode.ClearColor`) to make sure, and compare the token picture with `doc/media/token-infantry.png`.
2. **Let a frame draw before the slow work.** `PlaceWindow` already runs before `GameClient` is added (What the Planner Found). Add the screen only after one frame has drawn at the new size (`await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw)` or one `ProcessFrame`), and only when the window's size or mode changed, so `screenshot=`, `measure=`, `buildtime=`, `--resolution` and headless runs start as today. A frame that can't draw because the main thread is busy is what leaves the OS's black in the new area. A saved Borderless or Full screen choice must be in force before that wait, or `GameClient` resizes the window right after it: when the client screen is a `GameClient` and the run is not `screenshot=`, `measure=` or `buildtime=`, call `WindowModes.Apply` with the saved choice in `Main`, after `PlaceWindow`, and count a changed mode as a reason to wait. `WindowModes.Start` in `GameClient` then finds the window already right. After the `await`, check `IsInstanceValid(this)` (rule 17). Check that the splash still shows first and that `ProgramExit` and the problem notice still find their nodes.
3. **Start at the final size.** Only if both fail: compute the size before Godot shows the window. Godot reads `override.cfg` beside the program before it opens the window, but writing a file at start for the next start is fragile, so report it as a question instead of building it.

Keep the fixed sizes: `screenshot=`, `measure=`, `buildtime=` and `--resolution` skip the placement as today, and the minimum stays 800 by 600.

### Check

Record the start again and compare. If you can, record one more start with a saved Full screen choice in the scratch profile (set it in the Settings dialog of a first scratch run). Take one `docshot=title-screen` picture at 1920 by 1080 to confirm that pictures are unchanged.

### Documents

`doc/ux/title-screen.md`: the window opens on the splash's ground at its starting size. `doc/ux/modes-and-transitions.md`, if it describes the window's first frames.

**Tests:** `OpeningWindowTests`, build, `python tools/check_scene.py`, the recordings and the pictures.

---

## Phase 6: The Title Screen's Column and Footer Never Overlap

### Before

Take `docshot=title-screen` pictures at 800 by 600, 1152 by 648 and 1920 by 1080. The docshot decides whether Continue shows: check in `DocShots` and its Godot handler how it stages the entries, and take each size with Continue shown and hidden (if the docshot can't hide Continue, add a sample of one more `TitleModel.EntriesFor` case to the rule's tests instead, and say so). Measure in each picture the bottom of Quit and the top of the footer.

### Presentation

Add `AgentWars.Presentation/Panels/TitleLayout.cs`:

```csharp
public readonly record struct TitleLayout(float ColumnTop, float EntryHeight, float EntryGap, bool Scrolls);

public static TitleLayout For(float windowHeight, float headHeight, int entryCount, float footerHeight)
```

- `headHeight` is the tagline, the name and the spacer with their gaps, measured by the Godot side.
- The footer keeps today's anchoring: its top is `FooterRise = 44` above the window's bottom, so the footer's top is at `windowHeight - FooterRise`. `footerHeight` is passed so the rule can check that the footer itself fits. The column must end at least `MinimumGap = 16` above the footer's top.
- In order, the rule takes the first layout that fits:
  1. Today's: top 96, entries 48 high, 10 apart.
  2. The same entries, with the top lowered as far as needed, but not below `MinimumTop = 32`.
  3. Compact entries, 40 high and 6 apart, with the top as in step 2.
  4. Compact entries at `MinimumTop`, with `Scrolls = true`: the column scrolls in the room above the footer.
- Put every number in a named constant with a comment.
- Tests (`TitleLayoutTests`): at 648 and at 1080 with five entries, today's layout; at 600 with eight entries, no scroll; at a height below the minimum (such as 400) with eight entries, a scroll; the column's bottom is always at least `MinimumGap` above the footer's top when it doesn't scroll; a taller window never gives a smaller top.

The planner's estimate is that eight entries at 800 by 600 fit with compact entries. Use the heights that the pictures show, and if eight entries at 600 still need a scroll, report it and log it.

### Godot

In `TitleScreen`:

- Keep the head (tagline, name, spacer) in one `VBoxContainer` and the entries in another, inside a `ScrollContainer` whose vertical scroll shows only when `Scrolls` is true, whose horizontal scroll is off and whose `FollowFocus` is true, so that the arrow keys and a pad never move the focus out of sight.
- On `Resized` (and after `SetEntries`), measure the head's height and the footer's height, call `TitleLayout.For`, and set the column's position, each entry's `CustomMinimumSize.Y`, the entries' separation and the scroll's height.
- Keep the footer's anchoring, the focus rules and the buttons' look.

### After

Take the same six pictures. Quit never touches the footer, and the 1152 by 648 and 1920 by 1080 pictures with five entries look as before.

### Documents

`doc/ux/title-screen.md`: the column moves up, then its buttons get shorter, in a short window, so it never meets the footer, and it scrolls only below the smallest window. The reference has no title screen, so add nothing to Known Deviations. Add `TitleLayout` to Code Entry Points.

**Tests:** `TitleLayoutTests`, `TitleModelTests`, build, Guardrails, `python tools/check_scene.py`, and the pictures.

---

## Phase 7: The Game Options Popover and the Match Tab in One Section Shape

### Before

Take `panel=game-options`, `panel=settings-match` (with `match=western_europe sides=3 battles=off`) and `panel=lobby-options` (with `host=on network=this-computer`) at 1920 by 1080. Measure in each the pitch of two rows of lists, the pitch of two rows of checks, and the space from the last row of a section to the next section's title. Write the numbers in your report.

### One Section Builder

Both forms get one section shape: the Match tab's without its closing 4 px spacer (the owner's choice, in the decisions log). A section is the divider, a 4 px gap, the title and then its rows, with the form's row gap of 6 between all of them.

- Add `AgentWars.Presentation/Forms/OptionFormLook.cs` with the shared numbers: `RowGap = 6f`, `DividerHeight = 1f`, `GapUnderDivider = 4f`, `TitleFontSize = 11`, and `GapAboveFooter = 4f`. Check the existing values in `MatchOptionsPage.Part` and copy them; don't invent new ones.
- Add `AgentWars.Godot/Chrome/Forms/FormSections.cs` with one method that adds a section's head to a `FormColumns`: the divider (a `ColorRect` in `ChromeColors.Divider`), the gap and the title (11 px, `ChromeTheme.SemiBold`, muted). Nothing closes a section.
- `MatchOptionsPage.Part` and `GameOptionsPopover.Part` both call it, and their own copies go, with the popover's empty row. `LobbyParts.Rule()` stays, because the lobby uses it.
- The Match tab's footer buttons stand directly under its form, so `MatchOptionsPage.Rebuild` adds one spacer of `GapAboveFooter` after the last section. Without it the buttons touch the last row.
- `GameOptionsPopover`'s form takes `RowGap = OptionFormLook.RowGap`, as `MatchOptionsPage` does, and `MatchOptionsPage` uses the constant too.
- Keep `PopoverChrome.Place`, the 400 px floor (`PopoverWidth`), the equal margins and the wrapped checks.

### After

Take the three pictures again. The row pitches of the popover and the Match tab match within 1 px, the sections look alike, the Match tab is slightly tighter than before and its footer buttons keep their space. The popover is shorter, by about 26 px in the planner's arithmetic: measure its height before and after, and check that it no longer reaches the new-game screen's Game Options button at 1920 by 1080 and at 1152 by 648. If it still does, report it.

### Documents

`doc/ux/new-game-dialog.md`: the popover's sections and rows are laid out as the Settings Match tab's. `doc/ux/settings.md`, The Match Tab, if it names the spacing or the sections. `doc/ui-style-guide.md`, if it describes option forms.

**Tests:** build, Guardrails, `python tools/check_scene.py`, and the pictures. There is no Presentation rule beyond the constants, so no new unit test.

---

## Phase 8: New Games Start on Default for AI-Only Battles

### Presentation and Core

- `LobbyOptions.AiOnlyBattles` starts at `AiOnlyBattles.Balanced`. Update its comment.
- `AiOnlyBattleModes`: update the class remark that says the port starts with None. `ForRequest` and `FromStored` keep their behavior.
- `BattleLaunchOptions.Applied`: a `match=` start with `observe=on` and no `ai-only-battles=` keeps None, and `ai-only-battles=none` gives None. Make the launch's mode say whether it was given with a flag beside `Mode`, so that `BattlePicture` and `MatchLaunchTools`, which read `Mode`, stay as they are, and have `Applied` set the model's `AiOnlyBattles` to the given mode or to None when none was given, for every `match=` start. Find every caller of `Applied` first, and check that `load=` and `recording=` never reach it (they clash with the option).
- Check `LobbySetupMap` and every other `new LobbyOptions { … }`: the hosted lobby calls `ToMatchSettings(false)`, so the new default changes nothing there. Leave that as it is.

### Tests

- `LobbyOptionsTests`: the default is Balanced; an observed match from the defaults gets AI-only battles at Balanced with the beat limit of 30; a match with a human seat still gets None. Fix `AModeOfNoneGivesTheBattlesOffWhateverTheLimit`, which uses `LobbyOptions.Default`, by setting None in it.
- `BattleLaunchOptionsTests`: no mode gives None on a model whose default is Balanced; `ai-only-battles=none` gives None; `balanced` gives Balanced. Update the test that asserts `Assert.Same(model, …Applied(model))`.
- Check the other tests the planner found: `MapLaunchOptionsTests` (near line 449), `MatchOptionsEditTests` (near line 212) and `AiOnlyBattlesTests`. Change only those that test the default.

### The Forms and the Unattended Runs

- Take `panel=game-options` with Observe only ticked if the panel allows it, or open the new-game screen, tick Observe only and take the picture by hand with `screenshot=`. AI-only battles reads Default and the Beat limit list is enabled at 30.
- Check `measure=`, `screenshot=`, `buildtime=`, `tools.play_matrix` and `tools.doc_shots` by reading them: `match=` keeps None, `load=` keeps the file's value, the console's `--ai-only-battles` keeps `none`, and the documentation pictures load saved matches or have a human seat. Write in your report what you checked.

### Documents

- `AGENTS.md`: the status line "an observed match starts with AI-only battles off" becomes that a new game on the new-game screen starts with AI-only battles on Default, and that a match started with `match=` and `observe=on` turns them on only with `ai-only-battles=`. Also the Playing a Match in the Client paragraph that says to choose a mode other than None, the `ai-only-battles=` option text, and the console paragraph whose last sentence speaks of an observed match.
- `README.md` and `doc/README.md`: the same status line.
- `doc/multiplayer-v1.md`, Tactical Battles, "Defaults that differ": the client's new game now starts on Balanced as the reference's does, a `match=` start keeps None unless `ai-only-battles=` names a mode, and the console keeps `none`.
- `doc/combat-rules-v4.md`, the **Defaults** bullet of the tactical battles: an observed match from the new-game screen starts with AI-only battles on Default, and one started with `match=` keeps them off unless `ai-only-battles=` turns them on.
- Search `doc/` for any other sentence that says a new match starts at None (`rg -i "none" doc/ux doc/how-to-play.md doc/multiplayer-v1.md` near "AI-only"), and check whether any documentation picture shows the Game Options popover's AI-only list. The planner found none in `tools/doc_shots/shots.json`.
- `doc/ux/new-game-dialog.md`: remove the Known Deviation "A new match starts with AI-only battles at None", and say that the list starts at Default, as the reference's `DEFAULT_AI_ONLY_BATTLES` does, by the owner's request of December 25, 2026.
- `doc/how-to-play.md`: the two places that say the list starts at None.
- `doc/ux/settings.md`: only if it names the default.

**Tests:** `LobbyOptionsTests`, `BattleLaunchOptionsTests`, `MapLaunchOptionsTests`, `MatchOptionsEditTests`, `AiOnlyBattlesTests`, build, `python tools/check_scene.py`, and the picture.

---

## Phase 9: The This Computer Tab Reads Settings

### Code

- `SettingsDialog`: `_computerTab = TabButton("Settings")`. Put the three tab names in `AgentWars.Presentation` if they are not there yet (beside `AboutTexts.Tab`, such as a `SettingsTabs` class with `Match`, `Computer` and `About`), so a test can pin them.
- Keep `ThisComputerPage`, `SettingsPage.ThisComputer` and `panel=settings-computer` (see the decisions log).
- Comments that name the tab: change "This computer tab" or "the This computer page" to "the Settings tab". The planner found them in `SettingsDialog`, `AboutPage`, `MotionSetting`, `SettingsRows`, `ThisComputerPage`, `MatchChrome`, `LaunchPanel`, `EffectRows`, `MapPalettes` and `ClientPreferences`. Search again with `rg -i "this computer"` and read each hit: leave those that mean this machine, such as `network=this-computer`, `"listen": "this-computer"`, "kept on this computer" and the network messages.

### Documents

Search `doc/`, `README.md` and `AGENTS.md` with `rg -i "this computer"`, and change every place that names the tab. Where both could be meant, write "the Settings dialog" for the window and "the Settings tab" for the tab. The planner found them in:

- `doc/README.md`, `doc/how-to-play.md`, `doc/ux-specification.md`;
- `doc/ux/settings.md`, `doc/ux/top-bar.md` (which also leaves out About in its list of tabs: fix it to Match, Settings and About), `doc/ux/map-surface.md`, `doc/ux/terrain-legend.md`;
- `AGENTS.md`, `README.md` and `doc/README.md` say "the options of this computer" for the dialog: keep the meaning and make it read well with the new tab name.

Leave `doc/devleopment-plan-godot-v2.md`, which is a record of the past.

In `doc/ux/settings.md`, record the tabs as Match, Settings and About, and under Known Deviations that the reference has no tabbed Settings dialog, so the tab's name follows the owner's request of December 25, 2026.

### Check

Take `panel=settings-computer` at 1920 by 1080. The tabs read Match, Settings and About. No documentation picture shows the dialog.

**Tests:** a test that pins the tab names (`SettingsTabsTests`, if you added the class), build, Guardrails if you added a file, `python tools/check_scene.py`, and the picture.

---

## Phase 10: The Arrow, Flag and Text of a Message Line Centred

### Before

Take `docshot=messages-whole-screen` (a loaded match; see `tools/doc_shots` for how it is made, and run it with `python -m tools.doc_shots --scratch <folder> --only messages-whole-screen.png --output <scratch folder>`). Measure the middles of the arrow, the badge and the first line of text in a message line.

### Presentation

Add `AgentWars.Presentation/Messages/InlineMarks.cs`:

```csharp
public static ImmutableArray<float> TopOffsets(ImmutableArray<float> heights)
```

- The heights are those of the marks and of the text's first line, in row order. Each offset moves its item down so that all their middles meet at the middle of the tallest: `(tallest - height) / 2`, rounded to whole pixels the same way for every item.
- A text that wraps keeps its first line on that middle, and its later lines go down from there; the marks stay at the top.
- Tests (`InlineMarksTests`): equal heights give zeros; a short arrow and a tall badge centre on the badge; a row whose first line is the tallest moves only the marks; offsets are whole numbers and never negative.

### Godot

Add one helper in `AgentWars.Godot/Chrome` (such as `MarkRow.cs`) that builds a row from marks and a `ReportBody`: it measures each mark's minimum height and the text's first line height (the body's font height at its font size, plus nothing for line spacing), asks `InlineMarks.TopOffsets`, and puts each item in a `MarginContainer` with that top margin, all `ShrinkBegin` vertically. The words' container takes `SizeFlags.ExpandFill` horizontally, as the `ReportBody` in it has today, or the text wraps to almost no width. Measure the line height with the font that the words are drawn in: the broadcast's words use the italic font of `SpeechText`, not the theme's. Then:

- `MessageWindow.AddSection`: the message rows (arrow, badge, words) and the broadcast row (loudspeaker, words) use it.
- The arrow's `Label` takes `ChromeTheme.Bold`.
- `SpeechBody.Build`: the rows with a badge and the broadcast row use it, so the Reports tab lines up the same way. Its sender row (badge and name) too.
- The chat panel (`ChatHistoryView`, `ChatStagedList`) and the message window's tab buttons keep their layout (see the decisions log).

### After

Take the same picture. The arrow, the badge and the first line share a middle within 1 px, also when the text wraps. The words still take the row's whole width.

### Documents

`doc/ux/notifications-and-feedback.md`, Commander Message Window: the arrow is bold and the arrow, the flag and the first line of text are centred on one another. Under Known Deviations: the reference writes the arrow as plain text before the flag, and the port draws it bold, by the owner's request of December 25, 2026. `doc/ux/reports-tab.md`, if it describes the line's layout.

**Tests:** `InlineMarksTests`, build, Guardrails, `python tools/check_scene.py`, and the pictures.

---

## Phase 11: Order and Attack Lines Half as Wide

### Code

In `AgentWars.Godot/Terrain/OrderLineLook.cs`:

- `CoreHalfWidth = 0.225` and `CasingHalfWidth = 0.4`.
- `ArrowHalfWidth = 0.9` and `ArrowLength = 1.65`, three quarters of today's.
- `Dashed`, `Dotted`, `FlowSpeed` and the lifts stay.

Give the sight cue lines their own constants at today's widths: add `SightCoreHalfWidth = 0.45` and `SightCasingHalfWidth = 0.8` where `SightLayer` can read them (in `SightLayer` itself or a small `SightLineLook`), and pass them to `SightMesh.Build`. Change `SightMeshTests` only if it reads a constant; it passes literals today.

Move the widths into `AgentWars.Presentation` only if a test needs them; otherwise the comment on each constant says what it is and why it has that value.

### Check

On both maps, at every zoom (`view=wide`, `middle`, `close` and `closest`), look at the lines:

- World map: `docshot=movement-planning-ordered`, `docshot=ranged-attack-target` and `docshot=air-strike` through `python -m tools.doc_shots --scratch <folder> --only movement-planning-2.png,ranged-attack-2.png,air-strike.png --output <scratch folder>` (`--only` takes the file names of `tools/doc_shots/shots.json`, not the docshot names), which stage planned moves, attacks and an air strike. For the zooms, add `view=` by running the client by hand with the options that the shot uses, as `tools/doc_shots` prints them.
- A battle's map: `docshot=tactical-road-movement` (`tactical-road-movement.png`).
- A playback: `docshot=playback-last-turn` (`playback-last-turn.png`).

Look for a ribbon that flickers, breaks up on steep ground, or sinks under the terrain, and for a raised flight arc (`FlightArc.Raise`) that shows gaps. If one does, report it with the picture before you change anything else: the lift (`RouteLine.Lift = 0.4`) may need to stay or grow, which is a decision to log.

### Documentation Pictures

Make again, with `python -m tools.doc_shots --scratch <folder> --only <files>`, the pictures of the README and the guide that show order or attack lines: `movement-planning-1.png`, `movement-planning-2.png`, `ranged-attack-1.png`, `ranged-attack-2.png`, `air-strike.png`, `missile-launch.png`, `sealift.png`, `terrain-bonus-movement.png`, `tactical-road-movement.png` and `tactical-rail-movement.png`. Look at each one before you keep it. Look at the playback pictures (`playback-whole-screen.png`, `playback-expanded.png`, `playback-last-turn.png`, `recording-replay.png`) and the other map pictures that may hold a planned order (`global-fleet-crossing.png`, `stack-select-1.png`, `stack-select-2.png`, `unit-origin.png`, `messages-whole-screen.png`) too, and make them again only if they show order or attack lines. Run `python -m unittest tools.tests.test_doc_shots tools.tests.test_doc_media` after.

### Documents

- `doc/ux/map-overlays.md`: the table of shares of a hex (line 0.045, casing 0.0175 on each side, arrowhead 0.165 long and 0.18 wide; dashes and dots unchanged), and the Known Deviation about widths: the lines are half as wide as before, by the owner's request of December 25, 2026, so they hide less of a busy map, and are still about twice the reference's share of a coin. The sight lines keep their widths.
- `doc/ux/replay-panel.md`, where it says the sight lines share the order lines' numbers.

**Tests:** `SightMeshTests`, build, Guardrails if you added a file, `python tools/check_scene.py`, `tools.tests.test_doc_shots`, `tools.tests.test_doc_media`, and the pictures.

---

## Phase 12: The Turn Toast's Type and Spacing

### Before

Find a picture that shows the turn toast and the message window together: `docshot=messages-whole-screen` may, or load a sample match and press Ready once. Measure the toast's title size, its line size, the gap between its sections, and the same three in the message window. The planner expects: the window's titles are 13 px bold and its lines 12 px; its sections are apart by the body's default separation (Godot's 4 px); the toast's titles are 12 px bold with a whole blank line between sections.

### Presentation

Add `AgentWars.Presentation/Messages/MessageTypeLook.cs` with the shared numbers: `TitleFontSize = 13`, `LineFontSize = 12`, `SectionGap` (the measured gap of the message window). `MessageWindow` uses `SectionGap` for its body's separation, so the two can't drift apart. `ReportBody` takes `LineFontSize` in place of its literal 12.

### Godot

- `MapToast` shows a report as a `VBoxContainer` with the separation `MessageTypeLook.SectionGap`, holding one `ReportBody` for each section.
- `ReportBody` gets a method for one section in the toast's layout, such as `ShowToastSection(ReportSection section, FlagAtlas atlas)`: the flag of a side's title as today, the title in bold at `TitleFontSize` (with `PushFontSize`), the colon, and each line as a bullet, indented under its title, at `LineFontSize`. No blank line, because the box gives the gap. Remove the `bulleted` path from `ShowReport` once nothing uses it; the Reports tab's plain layout stays.
- `MapToast.ShowPlain` (an error) shows one body as today.
- `MapToast.Place` measures the box, not the single body: the width that it sets goes to each section's body, and the scroll's height takes the box's minimum height. Check a long report still scrolls inside 40 percent of the window.

### After

Take the same picture. The toast's titles and lines match the window's sizes and weights, and its sections are as far apart as the window's. Bullets, indents, flags and colons stay.

### Documents

`doc/ux/notifications-and-feedback.md`, The Map Toast: the sentence that says a report toast puts a blank line before every section now says its titles and lines take the message window's type and its sections the window's gap. Under Known Deviations: the reference's `appendMapToastMessageBody` leaves a blank line and its own sizes, and the port matches the message window, by the owner's request of December 25, 2026. Add `MessageTypeLook` to Code Entry Points.

**Tests:** build, Guardrails, `python tools/check_scene.py`, and the pictures. `MessageTypeLook` is constants only.

---

## Phase 13: An Air Unit's Wreck on the Hex Where It Was Destroyed

### Find Out First

Write tests in `AgentWars.Presentation.Tests/Playback/` that resolve real turns through Core, not hand-built tracks, so they show what the owner saw. Look at the existing playback tests for a harness that resolves a turn and builds a `PlaybackScript` from a seat's view; use it, or build one from the session test helpers that the other playback tests use. Cover:

1. An air strike whose striker the target's anti-air destroys, seen by the striker's side.
2. The same strike seen by the target's side, with the striker's base seen before the turn, and with it not seen.
3. An air unit's ranged attack that return fire destroys.
4. The same strike on a tactical battle's map (`BeatScript`, `BattlePlayer`).
5. Ground losses, which the rule below also reaches: a unit lost in melee after it moved into the fight's hex, a unit lost to ranged fire on its own hex, and a unit lost while it stood still. Record their wreck cells today, so the change can be checked against them.

For each, sample `PlaybackScript`'s wrecks over the whole playback and record on which cells a wreck plays and how often. Write the findings in your report and the decisions log before you change anything. If every air case already plays once on the hex of the loss, stop and report: the owner's case is one the planner didn't find, and the user must say which.

### The Rule

In `AgentWars.Presentation/Playback/UnitTrack.cs`, `WreckAt` places the wreck on `loss.Cell`, the cell the host recorded for the loss, at the time it uses today (`_phase.LossEnd(loss.Stage)`). It keeps returning null outside the wreck's window and when the unit has no position just before it. Only if the findings show a case where `loss.Cell` is wrong (not where the unit was destroyed), keep the track's cell for that case and log why.

The rule reaches every unit, not only air units. If a ground case of "Find Out First" gives a different cell under the new rule than today, and today's cell is the one where the unit stood when it was destroyed, apply `loss.Cell` to air units only (by the unit's kind, through the existing kind helpers), and log it. Otherwise keep one rule for every unit.

This gives each kind of air loss its hex:

- A striker or an air drop's carrier lost to anti-air: the target, where the host records it, as the reference does.
- The cargo of an air drop lost on the way: where the host records it.
- An air unit lost to return fire in a ranged attack: its own hex, where it stood when it fired.
- A failed ferry: where the host records it.

A unit has one loss in a playback (`PlaybackScript.TracksOf` keeps the first), so a wreck still plays once. The loss mark that `PlaybackScript` plays at `loss.Cell` is part of the same loss and stays. An air unit that survives flies home as today.

### Tests

- The tests of "Find Out First", now asserting one wreck on the loss's cell in each air case, and for the ground cases the cell they had before unless the decisions log says otherwise.
- `PlaybackWreckTests`: keep `AnAirUnitLostOverItsTargetWrecksThere`, and add a case with no flight whose loss cell differs from its standing cell, which now wrecks on the loss cell.
- `WreckMotionTests` and `PlaybackStageOrderTests` still pass.

### Documents

`doc/ux/resolution-playback.md`: a lost unit's wreck plays on the hex where the host recorded its loss, so an air unit shot down over its target wrecks there, and one destroyed by return fire wrecks on its own hex. The reference has no wreck, so add nothing to Known Deviations unless the hexes differ from where the reference draws the removed unit; if they do, list it there with the reason.

**Tests:** the new playback tests, `PlaybackWreckTests`, `WreckMotionTests`, `PlaybackStageOrderTests`, build, and `python tools/check_scene.py` only if `AgentWars.Godot` changed.

---

## Measurements

The splash's timings from Phase 4, three starts each, in milliseconds.

| Stage | Map data | Surface | Ground and images | Built on the main thread | Splash ended after | Longest still bar |
|---|---|---|---|---|---|---|
| Before the fix (1) | 4415 | 5205 | 797 | 830 (Build) | 12105 | about 1400 (terrain stage cap, then the build) |
| Before the fix (2) | 4709 | 5343 | 822 | 781 | 12513 | about 1400 |
| Before the fix (3) | 4344 | 5330 | 810 | 843 | 12155 | about 1400 |
| After the fix (1) | 4489 | 5187 | 834 | 908 in steps of 18, 481, 373, 29, 7 | 12364 | 493 |
| After the fix (2) | 4346 | 5303 | 814 | 780 in steps of 17, 357, 371, 28, 7 | 12166 | 380 |
| After the fix (3) | 4695 | 5207 | 808 | 927 in steps of 20, 472, 398, 30, 7 | 12563 | 486 |

The first frame after the build took about 75 ms in the runs before the fix.
