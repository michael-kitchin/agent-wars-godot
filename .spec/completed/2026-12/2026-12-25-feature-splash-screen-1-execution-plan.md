# Execution Plan: Startup Splash Screen and a Global Map That Shows at Once

## Goal

When the client starts on its title screen, a splash screen comes first. It replaces Godot's own boot splash and shows:

- the yellow "AW" of the Electron game's icon inside a single hexagon ring, extruded and lit from the side as live 3D, on a solid #14141C ground
- the subtitle `AGENT WARS (V0.1.0)`, or `AGENT WARS (DEVELOPMENT BUILD)` for a build with no version
- a centered progress bar under the subtitle that moves with each loading step

While it shows, the client reads the installed maps and loads the title screen's faint backdrop, which is the global map. The splash ends when that work is done and fades to the title screen. A later Start on that preloaded global map skips the loading screen. Regional maps keep today's loading screen.

The user's answers are in `.spec/2026-12-25-feature-splash-screen-1-decisions.md`. Its User rows are binding. Read them before you start.

## What Already Exists (Read These First)

| File | What it does now |
|---|---|
| `AgentWars.Godot/Main.cs` | Root node. Adds `GameClient` (or the map proof) and the Problems layer (CanvasLayer 90). |
| `AgentWars.Godot/Play/GameClient.cs` | Builds every screen. `_reading` is the worker that reads the installed maps. `titleFirst` decides whether the title screen opens. `BeginStart` takes the preview's map with `_preview.Take(...)` and shows the loading screen. `FinishStart` and `ShowMatch` show the match. **It is about 590 lines. Rule 09 wants 600 or fewer, so put new logic in new classes and keep the lines you add here few.** |
| `AgentWars.Godot/Play/TitleBackdrop.cs` | Loads the title backdrop through `LobbyPreview.UseForTitle(TitleBackdropChoice.MapFor(null, maps))`, which is the first installed map: `global` in catalog order. `IsSettled` is true once it is drawn or has failed, or when there is no map. |
| `AgentWars.Godot/Play/LobbyPreview.cs` | Owns the preview map. `BeginLoad` runs `MapLoader.Load(...)` on a worker with no step callback. `Take(mapId)` hands the loaded map (`UseLoaded`) or the running load (`UseRunning`) to a start and frees the preview's scene. |
| `AgentWars.Godot/Play/MatchStarter.cs`, `PreviewTake.cs`, `PreviewMaps.cs` | A start reuses the preview's map and remakes only its images. |
| `AgentWars.Godot/Terrain/MapLoader.cs` | The load. Its steps are the literal strings `"Reading the map data"` and `"Building the terrain"`, which `MatchStarter.cs`, `JoinedMapLoad.cs` and `GameClient.BeginStart` repeat. It logs `Map {id} loaded: map data … ms, surface … ms, ground and images … ms`. |
| `AgentWars.Presentation/Progress/LoadSteps.cs` | The loading screen's step weights. It already holds the same step texts in its tables. |
| `AgentWars.Godot/Play/SoloLoadFlow.cs` | `SoloLoadParts`, the parts-record pattern that `SoloStartParts` follows. |
| `AgentWars.Godot/Main.cs` | Adds `ProgramExit` (layer 100) and, without `screenshot=`, `measure=` or `buildtime=`, the Problems layer (90). |
| `AgentWars.Godot/Chrome/ChromeTheme.cs` | `ChromeTheme.SemiBold` and `Bold` are `SystemFont`s, which the title screen's name and buttons use. |
| `tools/check_scene.py` | Runs the client headless with no options for 120 frames and fails on any `ERROR:` or `WARNING:` line. With this work it runs the splash. |
| `AgentWars.Godot/Chrome/TitleScreen.cs` | The title screen. Its first button has keyboard focus. |
| `AgentWars.Godot/Chrome/Progress/WorkBar.cs` | The client's progress bar. `Show(new ProgressLook(ProgressKind.Bar, fraction))` draws a determinate fill at once. |
| `AgentWars.Godot/Chrome/Progress/WorkSpinner.cs` | A spinner. `Track(bool)` follows the 2 second rule. |
| `AgentWars.Godot/Chrome/MotionSetting.cs` | `MotionSetting.Reduced`. |
| `AgentWars.Presentation/Panels/TitleModel.cs`, `AgentWars.Core/Logging/BuildVersion.cs`, `AgentWars.Godot/ClientVersion.cs` | The version text: `BuildVersion.Of(ClientVersion.Informational)` returns `0.1.0-preview.1`, or null for a development build. |
| `AgentWars.Presentation/Map/MapLaunchOptions.cs` | Launch options: `Screenshot`, `Measure`, `DocShot` (enum, `None`), `Panel` (enum, `None`), `BuildTime` (from the merged PR), `OpensMapProof`, `NewGameScreenRequested`, `Network.Join`, `Network.Host`. |
| `AgentWars.Presentation/Map/DocShot.cs`, `DocShots.cs`, `AgentWars.Godot/DocShots/DocShotScenes.cs`, `ScreenDocShots.cs` | The `docshot=` picture tool. Follow how `title-screen` is wired. |
| `AgentWars.Godot/Assets/Fonts/noto-sans-latin-600-normal.woff2` | The bundled Noto Sans SemiBold. |
| `project.godot` | Has no `boot_splash` settings and no icon. |

Measured on the development machine, from the client log: the global map's preview load takes about 11 s (map data 4.5 s, surface 5.4 s, ground and images 0.8 s).

## Design

### Splash Screen

- **Owner.** A new node, `StartupSplash` (in `AgentWars.Godot/Play/`), is a `CanvasLayer` at layer 80. That is above the interface, below the Problems layer (90) and below the tips and the exit layer (100). `GameClient._Ready` adds it as its last child, only when `SplashModel.ShowsFor(options)` is true.
- **Look.** A new control, `SplashScreen` (in `AgentWars.Godot/Chrome/`), fills the window, with `MouseFilter = Stop` and `MouseForcePassScrollEvents = false`. From the back to the front:
  1. a full-rect `ColorRect` in #14141C with `MouseFilter = Stop`
  2. a centered `VBoxContainer` holding:
     - the logo: a `SubViewportContainer` (`Stretch = true`, `CustomMinimumSize` 360 by 360 px, `MouseFilter = Ignore`) with a `SplashLogo` `SubViewport`. With `Stretch = true` the container sets the viewport's size to its own, so give the viewport no size of its own.
     - 24 px of space
     - the subtitle: a `Label`, 20 px, color `ChromeColors.Text`, in a `FontVariation { BaseFont = ChromeTheme.SemiBold, SpacingGlyph = 4 }`, so it is the same family as the title screen's own name and buttons (a `SystemFont`) with 4 px of letter spacing
     - 20 px of space
     - the bar: `new WorkBar(320f, 8f)`, centered with `SizeFlagsHorizontal = ShrinkCenter`
- **Logo.** A new node, `SplashLogo` (in `AgentWars.Godot/Chrome/`), is a `SubViewport` with:
  - `OwnWorld3D = true`, so the title backdrop's 3D scene and its camera are never touched
  - `TransparentBg = true`, so the ground behind it is the same #14141C `ColorRect` and no square edge can show
  - `Msaa3D = Msaa4X`, which smooths the edges at the container's 360 px
  - one `Node3D` "Mark", turned −18° around Y and 6° around X, so the extruded sides catch the light. It holds:
    - the ring: a `MeshInstance3D` with an `ArrayMesh` built from `HexRingGeometry`. The hexagon is pointy-top, with an outer circumradius of 1.0, a band width of 0.16 and a depth of 0.18, centered on the origin.
    - the letters: a `MeshInstance3D` with a `TextMesh` `{ Text = "AW", Font = GD.Load<FontFile>("res://Assets/Fonts/noto-sans-latin-600-normal.woff2"), FontSize = 64, PixelSize = 0.0105, Depth = 0.14, CurveStep = 0.5 }`. Set `HorizontalAlignment = Center`, centered on the origin. The text's line box, not its capitals, is what centers vertically, so the capitals sit about 0.026 units low: move the letters' node by minus the mesh's `GetAabb().GetCenter().Y`. "AW" is wide: at this size the pair is about 1.05 units wide and its cap height about 0.48, inside an inner flat-to-flat width of about 1.41 (`2 × (1.0 − 0.16 / cos 30°) × cos 30°`). That matches the SO picture, where the letters' cap height is about 0.3 of the ring's inner height and they leave a clear margin to the sides. If you tune `PixelSize`, keep the letters' width at no more than 0.8 of the inner flat-to-flat width.
  - one `StandardMaterial3D` for both meshes: `AlbedoColor` #FFD740 (the icon's yellow), `Metallic = 0.25`, `Roughness = 0.32`, `MetallicSpecular = 0.6`
  - the lights:
    - a key `DirectionalLight3D` from the left, slightly above and in front, with `LightEnergy = 1.8`, aimed from (−3, 1.6, 2.2) toward the origin
    - a fill `DirectionalLight3D` from the right, aimed from (3, 0.4, 1.5) toward the origin, with `LightEnergy = 0.25`
    - Aim them with `Transform = new Transform3D(Basis.Identity, from).LookingAt(Vector3.Zero, Vector3.Up)`, not with `LookAt`, because `Node3D.LookAt` fails with "Node not inside tree" when it is called before the node is added, and the logo is built in its constructor or `_Ready` before its children are in the tree.
  - a `WorldEnvironment` with `AmbientLightSource = Color`, `AmbientLightColor = #14141C`, `AmbientLightEnergy = 0.6`, and the Filmic tonemap
  - a `Camera3D` with `Fov = 30`, placed at (0, 0, 4.6) with no rotation, so it looks down −Z at the origin (it sees about ±1.23 units, so the ring of radius 1.0 fits with a margin), and `Current = true`
  - nothing that animates. The logo is still, so reduced motion needs no rule of its own.
- **Progress.** `SplashProgress` (Presentation) turns a stage and the milliseconds spent in it into a fraction from 0 to 1. The stages are:

  | Stage | Weight | Expected duration |
  |---|---|---|
  | `ReadingMaps` | 0.08 | 1,000 ms |
  | `ReadingMapData` | 0.40 | 4,500 ms |
  | `BuildingTerrain` | 0.52 | 6,200 ms |
  | `Done` | — | — |

  The fraction is the sum of the earlier stages' weights, plus this stage's weight × min(0.9, elapsed ÷ expected). `Done` is 1.0. `StartupSplash` keeps the largest fraction it has shown, so the bar never moves back.
- **Stage source.** `SplashProgress.StageOf(bool mapsRead, bool backdropSettled, string? mapStep)`:
  - `ReadingMaps` while the maps are not read
  - `Done` when they are read and the backdrop is settled
  - `BuildingTerrain` when `mapStep` is `LoadSteps.BuildingTerrain`
  - `ReadingMapData` otherwise, including during the preview's 400 ms settle, when the step is still null

  `GameClient` passes three lambdas: `() => _reading is null`, `() => _backdrop.IsSettled`, `() => _preview.LoadStep`.
- **End.** The first frame whose stage is `Done` sets the bar to 1.0 and logs `Startup splash ended after {ms} ms` at Info. Two `_Process` calls later the splash fades, so the first render of the backdrop, which can be a long frame, happens while the splash is still opaque and does not use up the fade: a 0.4 s tween of the `SplashScreen`'s `modulate:a` to 0, or at once under `MotionSetting.Reduced`. After that the node calls `QueueFree`.
- **No minimum time.** If the packs are missing, the read fails or no map is installed, `_reading` is null and `IsSettled` is true, so the splash ends at once.
- **Input.** While the splash is in the tree, `StartupSplash._Input` calls `GetViewport().SetInputAsHandled()` for every `InputEventKey`, `InputEventJoypadButton` and `InputEventJoypadMotion`. Then Enter, the arrows and a pad cannot reach the title screen's focused New game button. Mouse input is stopped by the full-window `SplashScreen` (`MouseFilter = Stop`), not in `_Input`. It also sets `MouseForcePassScrollEvents = false`: by default Godot lets the wheel pass a control that stops the mouse, and it would zoom the backdrop's camera. Do not swallow mouse events in `_Input`: `_Input` runs before all GUI input, so swallowing mouse buttons there would also block the Problems notice (layer 90) and the exit layer (100) above the splash. Closing the window still works, because that is a window notification and not an input event.
- **Godot's boot splash.** In `project.godot` `[application]`, add `boot_splash/show_image=false` and `boot_splash/bg_color=Color(0.0784314, 0.0784314, 0.109804, 1)`, which is #14141C. Godot's logo is then gone, and the second before `Main._Ready` is plain #14141C.
- **When it shows.** `SplashModel.ShowsFor(options)` is true when either of these holds:
  - `LaunchScreens.OpensTitleScreen(options)`, and `Screenshot`, `Measure` and `BuildTime` are null, `DocShot` is `None`, `Panel` is `None`, and `OpensMapProof` is false
  - `options.DocShot == DocShot.SplashScreen`

  `LaunchScreens.OpensTitleScreen` is the `titleFirst` expression moved out of `GameClient._Ready` without change: `Match`, `Recording` and `Load` are null, `NewGameScreenRequested` is false and `Network.Join` is null. Change `GameClient` to call it. `host=on` already lands in the lobby, so add `!options.Network.Host` only in `ShowsFor` and not in `OpensTitleScreen`, which keeps today's title behavior exactly.
- **Picture tool.** `docshot=splash-screen` (title-screen context) shows the splash held at stage `BuildingTerrain` and fraction 0.6, and it never ends. Its ready check is "the node named `StartupSplash` is in the tree and the 3D logo has drawn at least two frames". `StartupSplash` is a `CanvasLayer`, so `DocShotParts.Shown<Control>` cannot find it: use `tree.Root.FindChild("StartupSplash", true, false) is StartupSplash { LogoDrawn: true }`. `LogoDrawn` is a public property of `StartupSplash` that compares `Engine.GetFramesDrawn()` with a count taken in its `_Ready`. `MapScreenshot`'s own readiness in `GameClient` (`_title.Visible && _backdrop.IsSettled`) also applies, so the picture is taken after the backdrop has loaded behind the held splash. This is how the look is checked in pictures, because `screenshot=` without it never shows the splash.

### Start on the Preloaded Global Map

- **Rule.** `StartCurtainRule.SkipsLoading(string mapId, bool previewDrawn)` is true only when `mapId` equals the global map's ID (`"global"`, ordinal) and the preview has that map drawn. A global load that is still running (`UseRunning`), a regional map, or a start with nothing previewed keeps the loading screen as today.
- **Which starts.** Only Start on the new-game screen goes this way (`GameClient.BeginStart`, which `match=` also reaches, but then nothing is previewed). The multiplayer lobby's start (`JoinFlow`), Continue and Load game keep their loading screen.
- **Where the code lives.** `GameClient.cs` is 590 lines, and this part would add about 35, so the start moves out of it before the curtain is added. A new class, `SoloStart` (in `AgentWars.Godot/Play/`, a plain class like `SoloLoadFlow`), takes a `SoloStartParts` record (rule 10, following `SoloLoadParts`) and owns today's `BeginStart` body and the curtain. `GameClient.BeginStart` keeps only the `model.Map` check, `_chosen = model;` and `_soloStart.Begin(model, summary);`.
- **Keeping the preview drawn.** The preview is kept on screen as a still picture of its last frame, taken without the interface. Keeping the 3D scene alive would put a second camera beside the match's, and the match's `CameraRig` makes itself current. A new node, `StartCurtain` (in `AgentWars.Godot/Play/`, a `CanvasLayer` at layer 80), does this:
  1. `Arm(CurtainTargets targets, Action proceed)` records `Engine.GetFramesDrawn()` and `Engine.GetProcessFrames()`, adds a full-rect transparent `Control` with `MouseFilter = Stop` and `MouseForcePassScrollEvents = false` (set the same two on every full-window control of the curtain, or the wheel zooms the camera behind it), sets `targets.InterfaceRoot.Modulate` to fully transparent, hides `targets.Tips` (the `TooltipLayer`, layer 100, so a tip that shows at the click is not caught in the picture) and waits. The lobby stays `Visible`, so `LobbyPreview.Sync` does not close the preview. Do not hide the root or the lobby instead: that fires `VisibilityChanged`, and `Sync` would free the preview.
  2. Each `_Process`, once `Engine.GetFramesDrawn()` is at least the recorded count + 2, it takes `GetViewport().GetTexture().GetImage()`. When the image is not null and not empty, it shows it as an `ImageTexture` in a full-rect `TextureRect` (`StretchMode = KeepAspectCovered`). Under `--headless` and in a window that cannot draw, such as a minimized one, the drawn-frame count does not move, so when `Engine.GetProcessFrames()` has advanced by 10 first, it shows a full-rect `ColorRect` in #14141C instead **without calling `GetImage()`**, which prints an `ERROR:` line under `--headless`. The same plain ground covers a null or empty image. Then it puts the modulate back to white and calls `proceed()` once. Without the process-frame limit a headless or minimized start would never begin.
  3. `proceed` is the rest of today's `BeginStart`: `Take`, hide the lobby, build the request and start the `BackgroundLoad<Started>`. The only difference is that `_loading.Visible` stays false. `_loading.Begin(name)` is still called, so a failure can show it.
  4. A 16 px `WorkSpinner` at the bottom left (offset 96 px left and 44 px from the bottom, like the title footer) is tracked as running, so it appears after 2 s.
  5. Each `_Process` after `proceed`, when `IsDrawn()` (a `Func<bool>`, `() => IsDrawn` of `GameClient`) is true, it waits two more `_Process` calls, as the splash does, fades the picture out over 0.3 s (at once under reduced motion), logs `Started on the preloaded map without the loading screen after {ms} ms` at Info, and calls `QueueFree`. The tips stay hidden until the curtain leaves the tree, so no tip of the match shows over the still picture.
  6. A guard: when `HasMatch()` (a `Func<bool>`, `() => _match is not null`) has been true for 30 s and the match has still not drawn, the curtain removes itself at once and logs `The start curtain was lifted because the match had not drawn after 30 s` at Info. What shows then is what today's start shows after the loading screen hides. This keeps a match whose first view never arrives from leaving the player behind a still picture that takes no input.
  7. `Lift()` removes it at once. `SoloStart.ShowFailure()` calls it and sets `_loading.Visible = true`, and `GameClient.FinishStart` calls `ShowFailure()` on a faulted start before `_loading.Fail(...)`.
  8. `SoloStart.Begin` does nothing while a curtain is armed and has not yet called `proceed`, so a second Start cannot run between the arming and the start.
- **During the curtain.** There is no Cancel button. Keys and pad input are swallowed in `_Input`, as on the splash, and mouse input by the full-rect controls. `_ExitTree` restores the modulate and the tips, so every way the curtain leaves (the fade, `Lift()`, the guard, the closing window) puts them back.
- **Memory.** The picture is one window-sized image. The preview's scene is freed by `Take` exactly as today, so the user's rule that two terrains are never held together still holds.

## Phases

Each phase ends with its targeted checks passing and is one reviewable commit, when the run's commit permission allows. Never name a phase or a step number in a commit, the code or `doc/` (rule 12).

Every phase follows the repository rules:

- an orienting comment on every type and member (rule 04)
- `CultureInfo.InvariantCulture` and ordinal comparisons
- no file over 600 lines
- at most 6 parameters
- a `.uid` file for every new Godot script, which `--import` writes and the `GodotScriptUidTests` guardrail requires

Run the PowerShell commands from the repository root. First run `$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')`, and set `APPDATA` and `LOCALAPPDATA` to a new scratch folder before any Godot run.

### Phase 1: Presentation Rules for the Splash

**Before anything else:**

1. Run `git branch --show-current`. It must print `feature/splash-screen-1`.
2. Run `git fetch origin`, then `git merge-base --is-ancestor origin/main HEAD`. It must exit with 0, which means main with the merged launch-option work (`MatchLaunchTools.cs`, `buildtime=`) is in the branch. If it is not, stop and report: an earlier step is meant to merge main, and this phase must not do it on its own.

**Add** a folder `AgentWars.Presentation/Splash/` with the namespace `AgentWars.Presentation.Splash`:

- `SplashModel.cs`, a static class:
  - `public const string BackgroundHex = "14141C";` and `public const string LogoHex = "FFD740";`
  - `public static string Subtitle(string? informationalVersion)`:
    - `BuildVersion.Of(...)` null gives `AGENT WARS (DEVELOPMENT BUILD)`.
    - Otherwise take the text before the first `-`. If it is exactly three dot-separated groups of digits, the subtitle is `AGENT WARS (V{core})`.
    - Otherwise it is `AGENT WARS (V{core.ToUpperInvariant()})`.
  - `public static bool ShowsFor(MapLaunchOptions options)`, as in Design.
- `SplashStage.cs`, the enum `ReadingMaps`, `ReadingMapData`, `BuildingTerrain`, `Done`.
- `SplashProgress.cs`, a static class with:
  - `Fraction(SplashStage stage, long millisecondsInStage)`
  - `StageOf(bool mapsRead, bool backdropSettled, string? mapStep)`
  - the weights and expected durations as named constants
- `AgentWars.Presentation/Map/LaunchScreens.cs`, with `OpensTitleScreen(MapLaunchOptions options)`.

**Change:**

- `AgentWars.Presentation/Progress/LoadSteps.cs` already names these step texts in its weight tables. Add `public const string ReadingMapData = "Reading the map data";` and `public const string BuildingTerrain = "Building the terrain";` beside its `Done`, with comments, and use them in its `Match` and `Saved` tables. Do not add a second class for the same texts (rule 06).
- `MapLoader.cs`, `MatchStarter.cs`, `JoinedMapLoad.cs` and `GameClient.BeginStart` (`_start.Begin("Reading the map data", …)`) use the `LoadSteps` constants in place of the literals. `rg` is not installed on this machine: search with `git grep -n -E "Reading the map data|Building the terrain" -- AgentWars.Godot AgentWars.Presentation`, or the Grep tool, and replace every hit outside `LoadSteps.cs`.
- `GameClient._Ready`'s `titleFirst` becomes `LaunchScreens.OpensTitleScreen(_options)`.

**Tests** go in `AgentWars.Presentation.Tests/Splash/`. Follow the test standards rule 03, with a comment block on each test.

- `Subtitle`:
  - null, `""` and `"1.0.0"` give the development text
  - `"0.1.0-preview.1+abc"` gives `AGENT WARS (V0.1.0)`
  - `"2.10.3"` gives `AGENT WARS (V2.10.3)`
  - `"1.2"` gives `AGENT WARS (V1.2)`
- `ShowsFor`:
  - true for no options, for `sides=3` and for `models=http://127.0.0.1:1` (the form `MapLaunchOptionsTests` uses)
  - false for each of `match=western_europe`, `load=a.sqlite`, `recording=a.agentwars`, `join=127.0.0.1`, `host=on`, `screenshot=a.png` (the map proof), `measure=a.json` (the map proof), `buildtime=a.json load=a.sqlite`, `panel=settings-about screenshot=a.png` and `docshot=title-screen screenshot=a.png`, and for the map proof (`map=global`)
  - Give each case the options it needs to be valid. The parser drops `panel=` and `docshot=` without `screenshot=`, and `buildtime=` without `load=`, so those options alone open the title screen and would show the splash. Assert `options.Problems` is empty in each case, so a case cannot pass for the wrong reason.
  - true for `docshot=splash-screen screenshot=a.png`, once Phase 2 adds it. Add that case in Phase 2.
  - Build the options with `MapLaunchOptions.Parse([...])` so the real parser is used.
- `OpensTitleScreen`: the same cases as today's `titleFirst`, with `sides=3` true and `match=western_europe` false.
- `Fraction`:
  - 0 at the start of `ReadingMaps`
  - never decreasing as the milliseconds grow within a stage
  - always below the next stage's start
  - each stage's start equal to the sum of the earlier weights
  - 1.0 at `Done`
- `StageOf`: every combination in the Design table.

**Verify:**

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Splash|FullyQualifiedName~LaunchScreens|FullyQualifiedName~MapLaunchOptions"
```

The build must have no warnings.

**Decisions to log:** none beyond the rows this plan's author already logged, unless you depart from the plan.

### Phase 2: The Splash Look and Its Picture Tool

**Add:**

- `AgentWars.Presentation/Splash/HexRingGeometry.cs`. It computes a closed, pointy-top hexagonal ring prism from `(double outerRadius, double bandWidth, double depth)` and returns an immutable record with:
  - `ImmutableArray<(double X, double Y, double Z)> Vertices`
  - `ImmutableArray<(double X, double Y, double Z)> Normals`
  - `ImmutableArray<int> Indices`, wound **clockwise** seen from the side the face's normal points to. Godot's front faces are clockwise (the `ArrayMesh` and `SurfaceTool` documentation say so), and the default material culls the back faces, so counter-clockwise faces would vanish.

  Each of the 6 sides gives four flat-shaded quads: front (+Z), back (−Z), outer side and inner side. Each quad has 4 vertices of its own and 2 triangles, so there are 96 vertices and 144 indices. Throw `ArgumentOutOfRangeException` when `bandWidth >= outerRadius × √3/2` or when a value is 0 or less.
- `AgentWars.Godot/Chrome/SplashLogo.cs` (the `SubViewport`), as in Design. It turns `HexRingGeometry` into an `ArrayMesh` with `Mesh.ArrayType.Vertex`, `Normal` and `Index` as `Vector3[]`/`int[]` arrays in a `Godot.Collections.Array` of size `Mesh.ArrayType.Max`. Declare that array with `using var` (rule 17, which `GodotCollectionLifetimeTests` checks). Keep the material, the lights and the camera in small private methods, so no method grows long.
- `AgentWars.Godot/Chrome/SplashScreen.cs` (the control), as in Design. Give it:
  - `public void SetFraction(double fraction)`, which calls `_bar.Show(new ProgressLook(ProgressKind.Bar, fraction))`
  - `public SplashScreen(string subtitle)`
- `AgentWars.Godot/Play/StartupSplash.cs` (the `CanvasLayer`, `Name = "StartupSplash"`), with these init properties:
  - `Func<bool> MapsRead`, `Func<bool> BackdropSettled` and `Func<string?> MapStep`
  - `bool Held`, for the picture tool: it stays at `BuildingTerrain` with fraction 0.6 and never ends
  - `public bool LogoDrawn`, for the picture tool's ready check, as in Design
  - the key and pad swallowing of Design, already in this phase, so the held picture cannot be changed by a stray key

  In this phase `GameClient._Ready` adds it only `if (_options.DocShot == DocShot.SplashScreen)`, with `Held = true`, so normal starts don't change yet. Phase 3 widens the guard to `SplashModel.ShowsFor(_options)`.
- `DocShot.SplashScreen` in `DocShot.cs` (with its comment, right after `TitleScreen`), a catalog row `("splash-screen", DocShot.SplashScreen, DocShotContext.TitleScreen)` in `DocShots.cs`, `DocShot.SplashScreen` added to the `ScreenDocShots` case in `DocShotScenes.For`, and its ready check in `ScreenDocShots.CanTry` as in Design (not `DocShotParts.Shown<Control>`, which finds only controls). Read how `DocShot.TitleScreen` is wired and copy it. Its crop is null, a full-window picture.

**Tests:**

- `HexRingGeometryTests`:
  - 96 vertices and 144 indices
  - every normal of unit length
  - every front-face normal (0, 0, 1)
  - every outer vertex at `outerRadius` from the Z axis, and every inner vertex at `outerRadius − bandWidth / cos 30°`
  - the bad arguments throw
  - for every triangle `(a, b, c)`, `((b − a) × (c − a)) · n < 0`, where `n` is its vertices' normal: in right-handed coordinates that is clockwise seen from the front, which tests Godot's winding
- The `ShowsFor` case for `docshot=splash-screen`.
- An existing `DocShots` catalog test may count or list the names. Run it and update it if it does.

**Verify:**

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Splash|FullyQualifiedName~DocShot"
dotnet test AgentWars.Guardrails.Tests --filter "FullyQualifiedName~Uid|FullyQualifiedName~GodotCollection"
& $env:GODOT_PATH --headless --path AgentWars.Godot --import
python tools/check_scene.py
```

Run `--import` after the build so the new scripts get `.uid` files, then run the guardrail test again if it failed before the import. `check_scene.py` is the load check that proves the scripts load. Do not take pictures in this phase. The "Try the feature" stage does that with `docshot=splash-screen`.

### Phase 3: Show the Splash at Startup

**Change:**

- `LobbyPreview`:
  - Add `private string? _step;`.
  - Add `public string? LoadStep => Volatile.Read(ref _step);` with its comment.
  - In `BeginLoad`, pass `step: s => { if (!token.IsCancellationRequested) { Volatile.Write(ref _step, s); } }` to `MapLoader.Load`, so a cancelled load that is still running cannot write a stale step after `CancelLoad`.
  - Set `_step` to null in `FinishLoad` and `CancelLoad`. `FinishLoad` announces the drawn map in the same frame, so the splash goes from `BuildingTerrain` straight to `Done` and never back to `ReadingMapData`.
- `GameClient._Ready`: replace the Phase 2 guard with `if (SplashModel.ShowsFor(_options))`, and pass the three lambdas from Design and `Held = _options.DocShot == DocShot.SplashScreen`. Add the node after the `Tips` layer, so it is drawn above the interface.
- `StartupSplash`:
  - the stage tracking (remember when the stage changed, and the largest fraction shown)
  - the `Done` fade and its log line
- `project.godot`: the two `boot_splash` keys from Design. Keep the file's existing order and spacing.

**Docs**, in the same commit:

- `doc/ux/title-screen.md`:
  - Under **Information Displayed**, a new paragraph "**The splash before the screen.**" It says what shows, when (only a start that opens this screen, never with a picture, measuring or match option), what it waits for (the installed maps and the backdrop, which is the global map in a full install), the bar's steps, that it takes no input, the 0.4 s fade (at once under reduced motion), and that Godot's own boot splash is the plain ground.
  - Replace "loads in the background after the title shows, so the buttons work at once" with words that say the backdrop now loads behind the splash.
  - Under **States**, add the splash as a state before the screen.
  - Under **Known Deviations**, add: the reference opens with no splash, and the port shows one by the user's decision.
  - Under **Code Entry Points**, add `StartupSplash`, `SplashScreen`, `SplashLogo` and `SplashModel`.
- `doc/ux/notifications-and-feedback.md`, **Machine Work**: the splash bar is determinate and shows from the first frame, unlike the 2 second rule, because the splash is itself the waiting screen.
- `doc/ux/modes-and-transitions.md`, **Transitions**: startup goes from the splash to the title screen.
- `doc/ux/input-map.md`, near the Escape and loading screen paragraph: the splash takes no key, pad or mouse input, and the window's close still works.
- `AGENTS.md` and `README.md`: "The Godot client opens on a title screen" becomes "The Godot client opens on a splash screen while it loads the global map, then on a title screen". In `AGENTS.md`, under **Running the Map**, add one sentence: the splash shows only on a start that opens the title screen, and `docshot=splash-screen` takes its picture.
- `THIRD-PARTY-NOTICES.md`, **Noto Sans**: "Place names use Noto Sans" becomes "Place names and the splash screen's logo use Noto Sans". Then run `dotnet test AgentWars.Guardrails.Tests --filter "FullyQualifiedName~Notices"`.
- Search `doc/` for "boot splash", "opens on the title screen" and "opens on a title screen", and fix each hit. `doc/README.md` has the same opening sentence as `AGENTS.md` and `README.md` on its line 7, and `AGENTS.md` says "opens on the title screen" under **Running the Map**.

**Verify:**

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Splash|FullyQualifiedName~Lobby"
dotnet test AgentWars.Guardrails.Tests --filter "FullyQualifiedName~Uid|FullyQualifiedName~Notices"
& $env:GODOT_PATH --headless --path AgentWars.Godot --import
python tools/check_scene.py
```

Check that `GameClient.cs` is still 600 lines or fewer. If it is not, move the `MapScreenshot` construction at the end of `_Ready` into a static method on `MatchLaunchTools`, or move the splash construction into a static `StartupSplash.AddTo(GameClient client, …)`, so the `GameClient` change stays one line. Do not split `GameClient` into `partial` files.

### Phase 4: Start on the Preloaded Global Map Without the Loading Screen

**Add:**

- `AgentWars.Presentation/Splash/StartCurtainRule.cs`, with `public const string GlobalMapId = "global";` and `SkipsLoading(string mapId, bool previewDrawn)`.
- `LobbyPreview.HasDrawn(string mapId)`: `IsDrawn && _loaded is not null && string.Equals(_choice.Loaded, mapId, StringComparison.Ordinal)`. The `_loaded` check makes sure `Take` hands the loaded map over (`UseLoaded`), so a start under the curtain never loads the map again for 11 s behind a still picture.
- `AgentWars.Godot/Play/StartCurtain.cs`, as in Design. Use these members:
  - `public void Arm(CurtainTargets targets, Action proceed)`, where `CurtainTargets` is a small record in the same file or its own file: `Control InterfaceRoot` and `CanvasLayer? Tips`
  - `public void Lift()`
  - `public bool IsArmed`, true from `Arm` until `proceed` has run
  - `public required Func<bool> IsDrawn { get; init; }` and `public required Func<bool> HasMatch { get; init; }`

  Start its clock when `proceed` runs, for the log line, and the guard's clock when `HasMatch()` first turns true.
- `AgentWars.Godot/Play/SoloStart.cs`, a plain class, and `SoloStartParts`, a `required`-init record in the same style as `SoloLoadParts` in `SoloLoadFlow.cs`. The parts are what today's `BeginStart` body reads: `Host` (the `Node` the curtain is added to, the `GameClient`), `InterfaceRoot`, `Tips` (`Func<TooltipLayer?>`, because `_tips` is made after the start's parts would be), `Lobby`, `Loading`, `Preview`, `Start` (the `BackgroundLoad<Started>`), `Gate`, `Settings`, `Commanders`, `Options` (`Func<MapLaunchOptions>`), `Packs` (`Func<string>`), `FreeMatch` and `ResetLoad` (`Action`s for `FreeMatch()` and `_soloLoad.Reset()`), `IsDrawn` and `HasMatch` (`Func<bool>`). Members:
  - `public void Begin(LobbyModel model, MapSummary summary)`: does nothing while `_curtain is { IsArmed: true }`. Otherwise it runs `FreeMatch` and `ResetLoad`, then, when `StartCurtainRule.SkipsLoading(summary.Id, Preview.HasDrawn(summary.Id))`, adds a new `StartCurtain { Name = "StartCurtain", … }` to `Host` and arms it with `() => Load(model, summary, curtained: true)`; else it calls `Load(model, summary, curtained: false)` at once.
  - `private void Load(LobbyModel model, MapSummary summary, bool curtained)`: today's body from `PreviewTake? take = _preview.Take(summary.Id);` to `_start.Begin(...)`, unchanged except that `_loading.Visible = !curtained`, and without `_chosen = model`, which stays in `GameClient`.
  - `public void ShowFailure()`: lifts the curtain, if any, drops it and sets `Loading.Visible = true`.
  - Drop the reference to the curtain when it frees itself: subscribe to its `TreeExiting`, or give it a `Finished` event. Keep the reference only in `SoloStart`.

**Change** `GameClient`:

- Field: `private SoloStart _soloStart = null!;` with its comment.
- `_Ready`: make it after `_tips` exists, in one statement like the `SoloLoadFlow` one, with `Tips = () => _tips`, `IsDrawn = () => IsDrawn` and `HasMatch = () => _match is not null`.
- `BeginStart(model)` keeps its comment and becomes the `model.Map is not MapSummary summary` check, `_chosen = model;` and `_soloStart.Begin(model, summary);`.
- `FinishStart`: in the faulted branch, call `_soloStart.ShowFailure();` before `_loading.Fail(...)`.
- `Cancel` and `_ExitTree` need no change. `Cancel` is reachable only from the loading screen, which a curtain hides until `ShowFailure` has removed it, and the curtain's own `_ExitTree` restores the modulate and the tips when the client closes.
- `GameClient.cs` gets shorter. Check that it is still 600 lines or fewer, and do not split it into `partial` files.

**Tests:** `StartCurtainRuleTests`:

- `("global", true)` is true
- `("global", false)` is false
- `("western_europe", true)` is false
- `("Global", true)` is false, because the comparison is ordinal

**Docs**, in the same commit:

- `doc/ux/new-game-dialog.md`, where Start and the loading screen are described: Start on the global map, when its preview is already drawn, hides the new-game screen and keeps the drawn map on screen as a still picture until the match's first picture is ready. It has a small spinner after 2 s and no Cancel. A failure shows the loading screen with its sentence and Back. Every other start shows the loading screen as before.
- `doc/ux/modes-and-transitions.md`: the same transition, in one line.
- `doc/ux/title-screen.md`: in the backdrop paragraph, say that the global backdrop that the splash loaded is what makes this start immediate, and that it is dropped, as before, when another map is previewed.
- `doc/ux/notifications-and-feedback.md`, **Machine Work**: the curtain's spinner.
- `doc/ux/input-map.md`: the start curtain, like the splash, takes no input, and has no Cancel.
- `doc/ux/new-game-dialog.md`, **Code Entry Points**: `SoloStart`, `StartCurtain` and `StartCurtainRule`. Under **Known Deviations**, the user's decision to skip the loading screen on the preloaded global map.

**Verify:**

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Splash|FullyQualifiedName~StartCurtain|FullyQualifiedName~Lobby"
dotnet test AgentWars.Guardrails.Tests --filter "FullyQualifiedName~Uid"
& $env:GODOT_PATH --headless --path AgentWars.Godot --import
python tools/check_scene.py
```

## Left for the Later Stages

The "Try the feature" stage starts the program with a scratch `APPDATA` and `LOCALAPPDATA`:

1. Run `& $env:GODOT_PATH --path AgentWars.Godot -- docshot=splash-screen screenshot=<scratch>/splash.png`. Look at the picture: the yellow AW in its ring, side-lit with visible extruded sides, no square edge around the logo, the subtitle centered below, and the bar centered below that at about 60 percent.
2. Run the client with no options, windowed. Check three things: the first frames are plain #14141C with no Godot logo, the bar moves with each step, and the log has `Startup splash ended after … ms` and then the title screen with its faint global backdrop.
3. From the title screen, choose New game and press Start on the global map. Check that no loading screen shows, the map stays on screen with no part of the new-game screen or a tip caught in it, the match appears, and the log has `Started on the preloaded map without the loading screen after … ms`. Then go back, choose a regional map and press Start: the loading screen shows as before. Also press Start on the global map while its preview is still loading: the loading screen shows.
4. Check that `docshot=title-screen screenshot=…` still takes the title screen with no splash.

The "Final review and full tests" stage runs every suite. Note that `tools/doc_shots` could later add a splash picture to the guide. That is not part of this work.

## Risks and How the Plan Meets Them

- **`TextMesh` with a `.woff2` font.** If the letters do not draw, check that `GD.Load<FontFile>` returned a font and that the font has outlines. Do not switch to a `SystemFont`, which would differ between machines.
- **The capture frame.** `GetImage()` reads back from the GPU once, which takes a few milliseconds. Waiting two drawn frames makes sure the frame without the interface is the one read. Under `--headless` the preview's scene is still built, so a start can go this way, but no frame is ever drawn there (checked with Godot 4.7.2). The limit of 10 process frames in Design starts the match on the plain ground.
- **A flat-looking ring.** The SO picture's ring has rounded edges, and this plan's ring is a plain prism with sharp, flat-shaded edges. If the "Try the feature" picture looks flat beside it, a narrow chamfer on the front edges (two more quads per side) is the first thing to try, with `HexRingGeometryTests` updated to the new counts. Do not add it before the picture shows it is needed.
- **The 3D logo under `--headless`.** `check_scene.py` starts the client with no options, so it now runs the splash with its `SubViewport`, `TextMesh` and lights under the dummy renderer, and fails on any `WARNING:` line. Read its output for a warning from the logo before you change anything else.
- **Focus under the splash.** The title screen's first button keeps focus while the splash swallows keys, so the title is ready the moment the splash ends.
- **The merged launch-option work.** `MatchLaunchTools.cs` and `buildtime=` come from main. Use them and don't rebuild them.
