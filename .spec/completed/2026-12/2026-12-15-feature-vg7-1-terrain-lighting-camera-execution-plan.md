# Execution Plan: Terrain, Lighting and Camera

## Goal

Deliver Milestone G7.1 of `doc/devleopment-plan-godot-v2.md`: a camera that glides, terrain hints for every terrain class, shallow water, a sun glint and waves, better shadows with ambient occlusion, stronger ground materials with a rebalanced palette, and a faint haze toward the far edge of the view. Two items carried over from earlier milestones are done here too: the slow frames when a turn changes, and the icons of the game menu's entries.

Read the decisions log first: `.spec/2026-12-15-feature-vg7-1-terrain-lighting-camera-decisions.md`. Its `User` rows are binding. In short:

- **Fog styling** means the haze toward the horizon. Fog of war keeps Electron's look, with no gray fog.
- **The camera:**
  - The wheel zoom eases over about 150 to 250 ms.
  - Home, the fit to units and the observer's re-centering glide.
  - A drag stays locked to the pointer, with no inertia.
- **Ground materials** may change the colors. That is a deliberate palette rebalance, and the terrain classes must stay easy to tell apart.
- **Water** gets a shallow band, a sun glint at nearer views, and waves at the closest view.
- **The hint models** are built in code, with no asset files.
- **Lighting** gets better shadows, the haze, and screen-space ambient occlusion where the frame budget allows. Each addition is measured, and dropped where a view goes over 16.7 ms.

| Phase | Result | Depends on | Size (code and tests) |
|---|---|---|---|
| 1 | The camera glides on the wheel, Home, the box zoom and the fit to units | Nothing | Medium, about 450 lines |
| 2 | A launch option that switches effects off for measuring, baseline numbers and pictures | Nothing | Small, about 150 lines |
| 3 | Terrain hints for forest, desert, plains, arctic and wetlands, in one hint layer | 2 | Large, about 900 lines |
| 4 | Small blocks on the standing urban cells of a match | 3 | Medium, about 450 lines |
| 5 | A shallow band along coasts and a faint sun glint | 2 | Medium, about 500 lines |
| 6 | Gentle waves at the closest view | 5 | Small, about 200 lines |
| 7 | Better shadows and screen-space ambient occlusion | 2 | Small, about 250 lines |
| 8 | Ground materials and the rebalanced palette | 2 | Large, about 800 lines |
| 9 | Haze toward the far edge of the view | 3, 5, 8 | Medium, about 300 lines |
| 10 | The slow frames when a turn changes | 3, 4 | Unknown until measured, usually small |
| 11 | Icons on the game menu's entries | Nothing | Small, about 100 lines |
| 12 | Everything measured together, pictures for the review round, and the documents finished | All above | Small, mostly documents |

Each phase can be committed on its own and leaves the client working. Filming may happen around December 18. If time runs short, stop after any phase. Phases 3 and 4 can ship fewer kinds of hint, as the plan for G7 allows.

## Rules for Every Phase

- **Targeted tests only.** Build with `dotnet build` (no warnings), then run the tests that the phase names. Don't run whole suites, end-to-end tests or smoke tests. A later stage does that.
- **Repeat new tests.** Run each new test class five times, at least twice while another build runs. No test may depend on a short time limit, a fixed wait, an order or another test.
- **Comments.** Every new type and member gets its orienting comment (rule 04) in the same edit, in the style of the files around it (`Purpose`, `When to use`, `Expected outcome`, `Exceptions`). A shader file gets the three-line header that `terrain.gdshader` has.
- **File size.** Files stay under 600 lines (rule 09), shaders included. `CameraRig.cs` has 604 lines today, and Phase 1 brings it under 600 first. `InspectionLayer.cs` has 593 lines, so don't add to it. `MapView.cs` has 542 lines, `MatchMap.cs` 529 and `TerrainView.cs` 388, and several phases add to them: put each per-frame strength in `LookBands`, and bookkeeping such as the blocks' changes in a type of its own, so that those files grow by a few lines each.
- **Shader errors.** `tools/check_scene.py` runs the client headless, where no shader is compiled, so it can't catch a shader error. After every change to a `.gdshader` or `.gdshaderinc` file, take one windowed picture and read its output for `SHADER ERROR`, `ERROR:` and `WARNING:` lines before you look at the picture.
- **The seam of a wrapping map.** The global map wraps at its world width, and its 16 terrain columns move around the camera. Anything drawn from world X that repeats, such as a ground pattern or a wave, must repeat a whole number of times across the world width on a wrapping map, or it shows a seam at 180 degrees and, for waves, a crack in the mesh. Round each period to `worldWidth / round(worldWidth / period)` on such a map.
- **One type to a file.** The repository's naming check refuses more, and so do the analyzers for some names. Read `doc/naming-conventions.md` before you name a new type.
- **Where code goes.** What is drawn, where, how strongly and in what color is decided in `AgentWars.Presentation`, with unit tests. `AgentWars.Godot` only makes meshes, materials and nodes from it, and sets shader values. No Godot type goes into `AgentWars.Presentation`.
- **No per-frame allocations.** Build meshes, materials and nodes when a map loads or a view arrives. Per frame, only set values, and only when they changed (rule from `doc/ux/map-surface.md`, Invariants).
- **Godot's own settings.** Set rendering settings from code, through `Environment`, `DirectionalLight3D` and `RenderingServer`, never in `project.godot`. Another branch edits that file.
- **Pictures and measurements are not test suites.** They are how the user's decisions are checked (each effect measured, the classes easy to tell apart), so each phase takes its own. They start the client, but they are not the full, end-to-end or smoke tests that the final stage runs.
- **Look at your pictures.** For each picture that a phase lists: build, take it, open it with the Read tool, and compare it with the same picture from Phase 2. Say in your report what you saw.
- **Read the client's output.** Godot exits with 0 after a script error. Run `python tools/check_scene.py` in each phase that changes `AgentWars.Godot`.
- **Documents.** Each phase updates the paragraphs that it makes wrong, in the same change. Phase 12 is only for what needs the whole.
- **Reference files.** Read them with `git -C ../agent-wars-public show v3.10.3:<path>`. Never change that clone.
- **No plan labels** in code, documents, commit messages or the decisions log (rule 12). Say what the work is.
- **Decisions.** When you choose something that this plan leaves open, or depart from it, append a row to the decisions log with `Implement the plan` as its stage and `Agent (<your model>)` as its source.

## Shared Files

The release packaging branch is merged into main (`f9c8788`), so `project.godot` and `export_presets.cfg` are free of it. This plan still sets rendering settings from code and doesn't edit them, because nothing here needs them. The branch `feature/vG3.7-tactical-battle-rules` (worktree `F:/Projects/Personal/agent-wars-godot-map`) ports the tactical battle rules in Core and Host only. It shares the status lines of `README.md`, `AGENTS.md`, `doc/README.md` and `doc/devleopment-plan-godot-v2.md` with this branch. Keep every edit to those files small, and don't build what it builds.

| File | Phase | The whole edit |
|---|---|---|
| `AgentWars.Godot/project.godot`, `AgentWars.Godot/export_presets.cfg`, `README.md`, `doc/README.md` | None | Don't edit them |
| `AGENTS.md` | 2, 12 | One row in the Running the Map table for `effects-off`, and in Phase 12 one sentence of The Project about the map's look |
| `doc/devleopment-plan-godot-v2.md` | 8, 10, 11, 12 | The G7.1 row, the sentence after the G7 table about the palette, the G4.2 line about the menu's entry icons, and the G4.5 line about the slow frames where a turn changes |

Before you edit `AGENTS.md` or the development plan, read what the other branch changed in it, without changing that worktree:

```powershell
git -C F:/Projects/Personal/agent-wars-godot-map diff $(git -C F:/Projects/Personal/agent-wars-godot-map merge-base origin/main HEAD) -- AGENTS.md doc/devleopment-plan-godot-v2.md
```

Don't touch the lines that it changes. If you must, stop and report it as a question.

## Pictures and Measurements

### Taking a Picture

Run from the repository root in PowerShell after `dotnet build`. `$S` is your own scratch folder, never a folder in the repository:

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
& $env:GODOT_PATH --path AgentWars.Godot --resolution 1280x720 -- match=western_europe sides=2 seed=1 observe=on view=close look=831f9dfffffffff matches=$S/matches screenshot=$S/alps-close.png
```

An observer sees every hex as explored. Leave out `observe=on` to see unexplored ground. Use `sides=6` on the global map. These places show each terrain:

| Place | Map | `look` | Shows |
|---|---|---|---|
| Alps | western_europe | `831f9dfffffffff` | Mountain, forest, plains, lakes |
| Paris | western_europe | `831fb4fffffffff` | Plains, and a city with many urban cells |
| Rotterdam | western_europe | `83196bfffffffff` | Coast, cities, sea, a national border |
| Cairo | global | `823e67fffffffff` | Desert, coast, a railway |
| Ganges | global | `823d8ffffffffff` | Plains, dense roads |
| Congo | global | `826a9ffffffffff` | Forest |
| Scandinavia | global | `8208f7fffffffff` | Coast, wetland, forest |
| Greenland | global | `820617fffffffff` | Arctic, stretched hexes |

Name each picture `<place>-<view>.png` in a folder for the phase, such as `$S/p3/cairo-close.png`. Phase 2 takes the baseline set in `$S/baseline/`. Keep it until Phase 12.

### Measuring Frame Times

The target is a 99th percentile of at most 16.7 ms. A six-seat global match is already near it at the wide view: the last measured medians were 16.3 ms wide, 15.9 middle, 14.0 close and 7.6 closest ([architecture-v1.md](../doc/architecture-v1.md), Measured Frame Times).

1. Check that no other Godot, Electron or test program is running, with the command lines in `Get-CimInstance Win32_Process`. If another session's program is running, wait. Never stop it.
2. Measure with the effect on and off **in the same build**, taking turns: on, off, on, off, on, off. Phase 2 adds `effects-off=` for this.

   ```powershell
   & $env:GODOT_PATH --path AgentWars.Godot -- match=global sides=6 seed=1 observe=on matches=$S/matches measure=$S/p5-on-global-1.json
   & $env:GODOT_PATH --path AgentWars.Godot -- match=global sides=6 seed=1 observe=on matches=$S/matches effects-off=glint measure=$S/p5-off-global-1.json
   ```

   For Western Europe use `match=western_europe sides=2`. Each file holds `views.<name>` with `p99_ms`, `average_ms` and `worst_ms` for `wide`, `middle`, `close` and `closest`.
3. Compare the **median** of the three 99th percentiles and of the three averages for each view. If the three 99th percentiles of a view differ by more than 2 ms, something disturbed them, so run three more of each and use all six.

**When an effect passes.** In each view, the median 99th percentile with the effect is at most 16.7 ms. Where the view is already over 16.7 ms without the effect, the effect may add at most 0.3 ms to the median.

**When it doesn't.** Apply the phase's remedies in order, measuring after each. If none is enough, keep the effect only in the views where it passes. Do that by lowering its distance band in its presentation class, so that it switches off at farther views. Log the numbers as a decision. Never change a zoom limit, and never drop another feature, to pass.

---

## Phase 1: The Camera Glides

**Why.** The user chose an eased zoom and gliding moves. Electron moves at once (`worldLeafletMap.ts` sets `zoomAnimation: false` and `inertia: false`), so this is a recorded deviation.

**What glides, and how:**

| Move | Glide | Ease |
|---|---|---|
| Wheel step, and `+` and `-` | 0.18 s | Ease-out cubic: `1 - (1 - s)^3` |
| Home | 0.45 s | Ease-in-out cubic |
| Shift-drag box zoom, on release | 0.45 s | Ease-in-out cubic |
| The fit to units (`FitTo`, the observer's turn) | 0.45 s | Ease-in-out cubic |

These stay instant: the opening view (`Configure`), returning from a battle (`Restore`), the pan that follows the console (`Nudge`), the measurement's pans, drag, the arrow-key pan, and Q and E. Screenshots therefore don't change.

`FitTo` also serves the replay's Follow units (`ReplayPlayer.FitWhenFollowing`), so that glides too. A measurement with `observe=on` ticks the automatic next turn (`GameClient` calls `PlayedMatch.AutoAdvance`), so the fit to units runs on each new turn during the measurement and now glides there. That is why the baseline of Phase 2 is taken after this phase, with the glide in it.

**Rules while a glide runs:**

- **A wheel step during a wheel glide** starts a new glide from the current pose. Its distance is the previous glide's end distance times `CameraPose.WheelFactor` to the power of the steps, inside the limits, and its anchor is the ground under the pointer now. Quick wheel steps therefore add up.
- **A drag** cancels the glide at the current pose as soon as it becomes a drag (after 5 px), and so do the arrow-key pan and the start of a Shift-drag.
- **Q and E** turn both ends of the glide, so the turn and the glide combine.
- **`Nudge`** moves both ends of the glide, so a console that folds during a glide doesn't fight it.
- **A change of the window's shape** keeps the glide. Each pose it gives is brought inside the current limits, its distance with `WithDistance` and its target with `ClampedTo`.
- **`Configure` and `Restore`** drop any glide before they apply their pose, because they set new limits and the measurement's `MatchMap.Place` calls `Configure` for each view. A glide left running would move the camera away from the measured view.
- **Escape** keeps today's behavior: it cancels an armed box drag, and that has no glide yet.

**Work in `AgentWars.Presentation/Surface`:**

- `CameraGlide.cs`, an immutable record:
  - `static CameraGlide Between(CameraPose from, CameraPose to, double seconds, CameraEase ease, CameraLimits limits)` takes the shortest way. On a map that wraps, it moves `to.TargetX` by whole world widths so that `|dx| <= WorldWidth / 2`. It turns by the shorter arc too.
  - `static CameraGlide ZoomAround(CameraPose from, double toDistance, double groundX, double groundZ, double seconds, CameraLimits limits)` is the anchored wheel glide. `toDistance` goes through `from.WithDistance(...)` first.
  - `CameraPose At(double elapsedSeconds, CameraLimits limits)`:
    - Let `s = clamp(elapsed / seconds, 0, 1)` and `e = ease(s)`.
    - The distance is `exp(lerp(ln d0, ln d1, e))`.
    - Anchored: the target is `from.Target + (1 - d / d0) * (ground - from.Target)`, the formula of `CameraPose.ZoomedAt`, so the anchor stays under the pointer at every moment. Otherwise the target is a straight `lerp`.
    - The rotation is `r0 + e * dr`, then `ClampedTo(limits)`.
    - When `s >= 1`, it returns exactly the end pose, brought inside the limits.
  - `bool IsDone(double elapsedSeconds)`, `CameraGlide Shifted(double dx, double dz)`, `CameraGlide Rotated(double degrees)` and `double EndDistance`. `Shifted` moves the anchor of a `ZoomAround` glide with both ends.
  - The constants `WheelSeconds` (0.18) and `FitSeconds` (0.45).
- `CameraEase.cs`: an enum, `EaseOut` and `EaseInOut`, with a static `Apply(CameraEase, double s)` in a small static class beside it (`CameraEasing.cs`).

**Work in `AgentWars.Godot/Terrain`:**

- **First, with no change of behavior,** move `CameraHome` and `CameraState` out of `CameraRig.cs` into `CameraHome.cs` and `CameraState.cs` in the same namespace. That leaves about 560 lines.
- **In `CameraRig`:**
  - Add the fields `_glide` (nullable) and `_glideElapsed`.
  - Add a private `GlideTo(CameraPose pose)`, which makes a `Between` glide with `FitSeconds`. `_home` and `FitTo` use it.
  - In `_Process`, advance the glide and apply its pose, and clear it when it is done. Turning and the arrow-key pan follow the rules above.
  - `ZoomAt`, `+` and `-` make a `ZoomAround` glide with `WheelSeconds`, or with the target as the anchor when no ground is under the pointer.
  - The box zoom's release makes a `Between` glide.
  - `HandleDrag`, the start of a Shift-drag and the arrow-key pan cancel the glide, and `Configure` and `Restore` drop it, as the rules say.
  - Keep `CameraRig.cs` under 600 lines. If it doesn't fit, move the press and drag handling into a class of its own. Don't squeeze lines together.

**Tests** in a new `AgentWars.Presentation.Tests/Surface/CameraGlideTests.cs`:

- **The ends.** At 0 the pose is `from`, and at or after the duration it is exactly `to`.
- **The distance** moves one way only, with no overshoot, at 20 points.
- **The anchor.** For a `ZoomAround` glide, the anchor's place on the ground stays where it was, within 1e-9, at 20 points. Compute it with `CameraPose.Position` and the same rule as `ZoomedAt`.
- **The end of a wheel glide** equals `CameraPose.ZoomedAt` for one step.
- **Wrapping.** On a wrapping map, a glide from X = 230 to X = -230 (width 479) goes the short way across the seam.
- **The turn.** From 350 to 10 degrees, the glide turns 20 degrees, not 340.
- **Limits.** `Shifted` and `Rotated` move both ends, and `Shifted` moves the anchor too, so the anchor rule still holds after a shift. A glide with a duration of 0 gives `to` at once. With limits whose largest distance is below the glide's end distance, every pose stays inside them.
- **Choose the anchor points inside the limits,** so that `ClampedTo` doesn't move the target and the anchor test measures the formula alone.

Run `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~CameraGlide|FullyQualifiedName~Camera"` and `python tools/check_scene.py`.

**Check by eye.** You can't turn the wheel. Start a live match (`match=western_europe sides=2 observe=on`) and confirm from the output that it runs with no error. Before you change any code, take `view=middle` and `view=close` pictures of a live match at the Alps into `$S/p1/before/`. Take them again after the change. They must be the same, because the opening view is instant. Put "the wheel, Home, the box zoom and the observer's turn feel smooth" on the list of what the user tries in the review round.

**Documents:**

- `doc/ux/map-surface.md`: Camera, with the table above in prose. Its two sentences about an observer's turn disagree today (the Opening view paragraph says the camera fits the box around the units, and "While the next turn starts by itself" says it keeps the player's zoom). `FitTo` changes the distance, so make the second match the first. Add a new Known Deviations entry under The User's Decisions, "The camera glides", with Electron's settings as the contrast.
- `doc/ux-specification.md`, Camera: one sentence.
- `doc/ux/input-map.md`: if it describes the wheel or Home, one sentence each.

---

## Phase 2: Switches for Measuring, and the Baseline

**Why.** Every later phase measures an effect against the same build without it. A launch option does that without a second build.

**Work:**

- **`AgentWars.Presentation/Map/LookEffect.cs`:** an enum of `Hints`, `Blocks`, `Shallow`, `Glint`, `Waves`, `Shadows`, `Ssao`, `Materials` and `Haze`, with its comment.
- **`AgentWars.Presentation/Map/MapLaunchOptions.cs`:**
  - `effects-off=<names>` takes a comma-separated list of the lower-case names `hints, blocks, shallow, glint, waves, shadows, ssao, materials, haze`.
  - It goes into a property `ImmutableHashSet<LookEffect> EffectsOff`, empty by default.
  - An unknown name is a problem, reported in `Problems`, and the known names in the list still count.
  - An empty value switches nothing off and is not a problem. A repeated name counts once.
  - The option goes with every other option. It does not set `ProofRequested`, and it is in none of `ProofOnly`, `MatchClashes` and `RecordingClashes`, so `effects-off` alone, or with only `sides`, `observe`, `seed` or `matches`, still opens the title screen, and with `screenshot` and `sides` still the new-game screen.
  - Update the type's comment, which lists the options.
- **`AgentWars.Godot/Terrain/LookSwitches.cs`:** a static class with one property, `IsOn(LookEffect effect)`. It reads `MapLaunchOptions.Parse(OS.GetCmdlineUserArgs()).EffectsOff` once, lazily. `Main`, `MapView` and `GameClient` already parse the same arguments this way. Its comment says that it is for measuring and holds no game state.
- **Each later phase** asks `LookSwitches.IsOn` where its effect is made, and leaves the effect out when the answer is no.

**Tests:** in `Map/MapLaunchOptionsTests`, add these cases:

- One name.
- Several names.
- An unknown name next to a known one.
- An empty value: nothing off and no problem.
- `effects-off` together with `match=`, `recording=` and `map=`, with no new problem.
- `effects-off` alone: `OpensMapProof` and `NewGameScreenRequested` are false. With `screenshot` and `sides`: `NewGameScreenRequested` is true.

Run `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~MapLaunchOptions"` and `python tools/check_scene.py`.

**The baseline:**

- **Frame times.** Measure the global match and Western Europe three times each, as **Measuring Frame Times** says, and keep the files as `$S/baseline/<map>-<n>.json`.
- **Pictures.** Take every place in the table at `middle`, `close` and `closest`, plus Paris and Cairo unexplored (without `observe=on`) at `close`, in `$S/baseline/`.

**Documents:** `AGENTS.md`, one row in the Running the Map table: `effects-off` takes a list of effects that are switched off, for measuring each effect against the same build. Read **Shared Files** first.

---

## Phase 3: Terrain Hints

**Why.** `doc/ux-specification.md`, Map Look, lists one hint for each terrain class, and only trees exist. Hints must be sparse, low and muted, never take a click, never stand where a coin stands, and never show on an unexplored hex.

**The hints:**

| Terrain | Hint | Count in a hex | Size in world units | Shown at camera distance |
|---|---|---|---|---|
| Forest | Trees: a 5-sided trunk and two stacked 6-sided cones | 40 | 0.45 to 0.65 high | Every distance |
| Desert | Dunes: a low ridge, all of a hex facing one wind direction within ±15 degrees | 6 | 1.6 long, 0.6 wide, 0.12 high | Every distance |
| Desert | Rocks: a squashed, uneven 6-sided double pyramid | 5 | 0.2 to 0.3 across | 140 or nearer |
| Plains | Grass tufts: three thin, leaning blades | 30 | 0.15 to 0.2 high | 90 or nearer |
| Arctic | Ice floes: a flat 6-sided slab with an uneven top | 10 | 0.5 to 0.9 across, 0.08 to 0.2 high | Every distance |
| Wetlands | Reeds: five thin blades | 24 | 0.25 to 0.35 high | 90 or nearer |
| Coastal, Mountain, and land in a Water hex | None | 0 | | |

Starting colors in sRGB, to be checked by eye against the ground in this phase and again after the palette changes in Phase 8:

| Hint | Color |
|---|---|
| Trees | `29522E`, the color trees have today |
| Dunes | `C8A060` |
| Rocks | `7A6A58` |
| Grass tufts | `6E8F45` |
| Ice floes | `EEF4FA` |
| Reeds | `5A7A4A` |

Each instance varies its value by ±8% through the multimesh's instance color. Hints cast no shadows, as trees cast none today.

**Work in `AgentWars.Presentation/Surface`:**

- **`HintKind.cs`:** an enum of `Tree`, `Dune`, `Rock`, `GrassTuft`, `IceFloe`, `Reed` and `Block` (blocks come in Phase 4).
- **`HintKinds.cs`:** the table above. Its members:
  - `ImmutableArray<(HintKind Kind, int PerHex)> For(TerrainKind terrain)`
  - `RgbColor ColorOf(HintKind)`
  - `(double Low, double High) SizeOf(HintKind)`
  - `double ShownUntil(HintKind)`, which is `double.PositiveInfinity` for every distance
- **`HintSpot.cs`:** a record of `WorldPoint Point`, `double Yaw` in radians, `double Scale` from the size range, and `double Shade` from -0.08 to 0.08.
- **`HintPlacement.cs`** replaces `TreePlacement.cs`, with the same rules for the spread over the hex, the polar limit, water and the coin's free circle.
  - Its signature is `Place(MapSurface surface, HexCell cell, WorldPoint? coin, HintKind kind, int count)`.
  - The hash text is `"{cell}:{index}:{axis}"` for trees, exactly as today, so the trees stay where they are. Every other kind uses `"{cell}:{kind}:{index}:{axis}"`.
  - The yaw, scale and shade come from axes 2, 3 and 4 of the same hash.
  - A dune's yaw is one angle for the hex, from the hash of `"{cell}:wind"`, plus or minus 15 degrees.
  - Delete `TreePlacement.cs` and move its tests.

**Work in `AgentWars.Godot/Terrain`:**

- **`HintMeshes.cs`:** builds one `ArrayMesh` for each `HintKind`, at unit size with the base on y = 0, with flat normals. Use `SurfaceTool` and `GenerateNormals` after setting flat shading. Comments describe each shape.
- **`hint.gdshader`:** a lit spatial shader. `ALBEDO` is the instance color, `ROUGHNESS` is 1 and `SPECULAR` is 0. Phase 9 adds the haze to it.
- **`HintLayer.cs`** replaces `TreeLayer.cs` and implements `IGroundLayer`:
  - It makes one `MultiMeshInstance3D` for each terrain chunk and hint kind that has instances, as a child of its column. That is how trees are grouped today.
  - Each has a custom box that includes the tallest hint, and `UseColors`. The transform carries the yaw and scale, and stands on the drawn ground.
  - `Build(TerrainView, HintGround, HashSet<HexCell> hidden)`.
  - `Hide(HashSet<HexCell> hidden)` rebuilds **only the groups of chunks whose hexes changed**, not every group as `TreeLayer.Hide` does today.
  - `Refresh()` follows the relief.
  - `ShowFor(double cameraDistance)` sets `Visible` on a group only when its kind's answer changes.
  - Delete `TreeLayer.cs`.
- **`HintGround.cs`** replaces `ForestGround`: `ImmutableArray<(HexCell Cell, TerrainKind Terrain)> Cells` and `ImmutableArray<HexCell> KeepFree`.
- **`SceneContent`, `MapLoader` and `BattleLoader`:** `ForestCells` becomes `HintCells`, with every hex or tactical cell whose `HintKinds.For` is not empty. `KeepFree` keeps today's meaning: in a match any hex can hold a coin, so `MapLoader` passes every hint cell, as it passes every forest cell today. The map proof and a battle pass the cells of their coins.
- **`MapScene`:** `_trees` becomes `_hints`. Add `public void ShowHintsFor(double cameraDistance)`.
- **`MatchMap` and `MapView`:** call it in their per-frame update with `_rig.Pose.Distance`.
- **`LookSwitches.IsOn(LookEffect.Hints)` off** gives trees only, as today, so the cost of the new kinds can be measured.

**Tests:**

- New `Surface/HintPlacementTests`:
  - The trees are the same points that the old placement gave, for five forest hexes on each map. Copy the expected points from a run of the old code before you delete it, and write them into the test.
  - No spot is in water, outside its hex, or inside the coin's circle.
  - Each kind's count is at most its `PerHex`.
  - The spots of two kinds differ.
  - The dunes of a hex share one direction within ±15 degrees.
  - Placement is the same on a second call.
- New `Surface/HintKindsTests`:
  - Every land `TerrainKind` but Coastal, Mountain and Water has hints.
  - Every hint is lower than a coin's hover minus its radius (`TokenPlacement`).
  - Sizes are positive, with low at most high.
- The moved tests of `TreePlacement`.

Run `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~HintPlacement|FullyQualifiedName~HintKinds|FullyQualifiedName~Placement"` and `python tools/check_scene.py`.

**Pictures:**

- Cairo, Congo, Scandinavia and Greenland at `middle`, `close` and `closest`.
- The Alps at `close`.
- Paris unexplored at `close`: no hints on unexplored hexes.
- A battle: `& $env:GODOT_PATH --path AgentWars.Godot -- map=western_europe battle=831f9dfffffffff screenshot=$S/p3/battle-alps.png`.

Each kind must read as its terrain and must not hide the coins, the hex edges or the borders.

**Measure:** hints on, and `effects-off=hints`.

**Remedies, in order:**

1. Halve the grass tufts and reeds.
2. Lower their `ShownUntil` to 60.
3. Halve the rocks.

**Documents:**

- `doc/ux/map-surface.md`, Terrain and Exploration: the hints table. Under Not Built Yet, drop "the terrain hints other than trees", or name what is left.
- `doc/architecture-v1.md`, Terrain Hints: the layer, the grouping, and the partial rebuild.
- `doc/ux-specification.md`, Map Look: the hint table stays, with a sentence that they are built.
- `doc/licensing-and-data-v1.md`, Open Items: "Where the terrain hint models come from" is answered. They are built in code, so no asset or license entry is needed. Move the answer into the document's text and drop the row.

---

## Phase 4: Urban Blocks

**Why.** Map Look lists small blocks for urban ground. No terrain kind is urban: urban cells are tactical cells inside a hex. So the blocks stand on a match's urban cells.

**Rules:**

- **Where blocks stand.** One block stands on each **standing** urban tactical cell of an explored hex. These cells get no block:
  - A cell with a city name, because its yellow disk stands there in the close view.
  - An airport or seaport cell.
  - A cell inside the coin's free circle.
- **What counts as standing.** The lost urban cells are the first `start.UrbanCells - now.UrbanCells` urban cells in cell order **that are neither an airport nor a seaport**, named or not. This is the rubble rule of `InfraMarks.Close`, which counts lost cities only in its branch for cells without an airport or seaport, so a block never stands where rubble lies.
- **How many.** At most 24 blocks in a hex, the first ones in cell order.
- **Size.** A block is 0.28 by 0.28 units across and 0.25 to 0.5 high. Its color is `9A948A`, varied by ±8% in value. Its yaw comes from the hash.
- **Where they show.** Blocks show at every distance, only on match maps, and never in the map proof or a battle.

**Work in `AgentWars.Presentation`:**

- **`Board/UrbanSpots.cs`:**
  - `static UrbanSpots Prepare(GameMap map, MapSurface surface, int strategicResolution)` runs once, on the loading worker. For each strategic hex, it keeps the ordered list of its urban tactical cells that are neither an airport nor a seaport, each with a `HintSpot?`. Airport and seaport cells are left out of the list, not kept as null, because they don't count toward rubble. The spot is null for a cell that gets no block for a reason other than loss: a city name, or the coin's free circle, which every hex of a match keeps.
  - `ImmutableArray<HintSpot> Standing(HexCell hex, int lost)` skips the first `lost` entries and takes the first 24 spots that are not null.
  - Its comments say why it is prepared once: about 343 tactical cells per hex would otherwise be read on every turn.
- **`Surface/HintPlacement.cs`:** add `ForCell(MapSurface surface, HexCell tacticalCell)`. It gives the spot at the tactical cell's center, with the yaw, scale and shade from the cell's hash.

**Work in `AgentWars.Godot`:**

- **`SceneContent`:** an init property `UrbanSpots? Urban`, set by `MapLoader` for match maps only.
- **`HintLayer.ShowBlocks(IReadOnlyDictionary<HexCell, ImmutableArray<HintSpot>> blocks)`:** keeps the last set of each hex, and rebuilds only the block groups of chunks where a hex's set changed.
- **`MatchMap.Show`:** for each explored hex, `Standing(hex, lost)` with `lost` from `board.Marks` (`Start.UrbanCells - Now.UrbanCells`, 0 for a hex without marks). Recompute only the hexes whose explored state or lost count changed since the last view. Keep that bookkeeping out of `MatchMap.cs`: a presentation type, such as `Board/UrbanBlockChanges`, keeps the last explored state and lost count of each hex and gives the hexes whose blocks changed, with their new spots. `MatchMap.Show` passes its answer to `HintLayer.ShowBlocks`.
- **`LookSwitches.IsOn(LookEffect.Blocks)` off** leaves the blocks out.

**Tests:**

- New `Board/UrbanSpotsTests` on the Western Europe test map. Use the fixture that `InfraMarksTests` uses.
  - The cells left out for loss are exactly the cells that `InfraMarks.Close` marks as rubble, for losses of 0, 1, 3 and all.
  - No spot is on a named, airport or seaport cell.
  - At most 24 spots in a hex.
  - Preparing twice gives the same result.
  - A hex with an urban airport or seaport cell before its other urban cells: the losses still fall on the same cells as the rubble. Find such a hex in the fixture, or note that none exists.
- New tests of the bookkeeping type: the same board twice gives no changed hex, and a hex that is explored or loses a city is the only one that changes.

Run `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~UrbanSpots|FullyQualifiedName~UrbanBlock|FullyQualifiedName~InfraMarks"` and `python tools/check_scene.py`.

**Pictures:**

- Paris and Rotterdam at `close` and `closest`.
- Cairo at `close`.

The yellow disks and the airport and seaport marks stay readable, and no block stands under a coin.

**Measure:** the whole set, and `effects-off=blocks`. Also time the first picture of the global match (the start-up time in the measure file). It may grow by at most 0.5 s.

**Remedy:** cap blocks at 12 in a hex.

**Documents:**

- `doc/ux/map-surface.md`: the urban row of the hints table.
- `doc/architecture-v1.md`, Terrain Hints: one sentence on `UrbanSpots`.

---

## Phase 5: A Shallow Band and a Sun Glint

**Why.** The user chose a lighter band along coasts and a faint glint at the nearer views. Open sea keeps its colors.

**Rules:**

- **The shallow band.** Sea within `SeaLook.ShallowWidth` (2.5 world units, a quarter of a hex) of land is lighter. It mixes toward `SeaLook.ShallowTint` (`3C7BA0`) by `0.45 * (1 - d / width)^2`. The band also shows on unexplored sea, because the water's shape already shows there.
- **The glint.** Water pixels get `ROUGHNESS` 0.3 and `SPECULAR` 0.5, scaled by the glint's strength, with a normal tilted by the slope of the ripple noise, up to 0.15. The strength is full up to 35% of the map's largest camera distance and gone at 50% (`SeaLook.GlintStrength`).
- **The sea keeps its colors away from the glint.** A lower roughness and a specular above 0 also reflect the environment's ambient and background light over the whole sea, not only the sun's highlight. That would lift the dark seas that `TerrainPaletteTests` and the coastline's contrast rely on. Compare a pixel of open explored sea and of unexplored sea, away from the highlight, with the baseline: each channel must stay within 3. If it doesn't, draw the glint in the shader instead, as emission from the sun's direction (a uniform from `MapLight`) with a narrow highlight, and leave `ROUGHNESS` and `SPECULAR` as they are. Log which way was kept.
- **Battles** use the same shader and get the band too. Check it on the battle picture.

**Work in `AgentWars.Presentation/Surface`:**

- **`ShoreDistanceGrid.cs`:** `static byte[] Build(MapSurface surface, int factor, double widthWorld, out int columns, out int rows)`.
  - Work on a grid `factor` times coarser than the surface. Use a factor of 4.
  - A coarse texel is land when any of its texels has a water share below 128.
  - Each value is the distance from the coarse texel's center to the nearest land texel, in world units, capped at `widthWorld` and scaled to 0 to 255. Land is 0.
  - Use a two-pass 3-4 chamfer distance, then convert with the coarse texel's world size.
  - On a wrapping map, run the passes over the columns twice, so that distances cross the seam.
  - The comments say why the grid is coarse: about 3 million coarse texels on the global map, built on the loading worker.
- **`SeaLook.cs`:** the constants above, `GlintStrength(double distance, double maxDistance)` in the style of `SeaRipples.Strength`, and `WaveStrength`, which Phase 6 fills in.

**Work in `AgentWars.Godot/Terrain`:**

- **`TerrainImages`:** an `Image Shore` in format `R8`, built on the worker after the surface, through the same `EngineGate.TryRun` as the other images, and disposed in `Release`.
- **`TerrainView.Build`:** sets `shore` (a sampler with linear filtering) and `shore_width`. Add `SetGlintStrength(double)`.
- **`sea_look.gdshaderinc`:** `vec3 shallow_sea(vec3 sea, float shore)` and `vec3 glint_normal(vec2 world, float strength)`, which reads `ripple_noise` at the ripples' two scales.
- **`terrain.gdshader`:** include it. Mix the band into `sea` before the coastline. For water, mix `ROUGHNESS`, `SPECULAR` and the normal by `water * glint`.
- **`LookBands.cs`** (new): one place that turns the camera's pose into shader strengths.
  - `Update(CameraPose pose, double maxDistance)` sets the glint, and in later phases the waves, ambient occlusion and haze.
  - It sets each value only when it changed by more than 0.01.
  - `MatchMap` and `MapView` make one and call it in their per-frame update.
  - The ripples stay with `DetailTracker`.
- **`LookSwitches`:** `shallow` off sets the band's width to 0, and `glint` off holds its strength at 0.

**Tests:**

- New `Surface/ShoreDistanceGridTests` on small made-up surfaces. Use the helpers in `GroundFactory` and `MapFixture` if they fit, or build a `MapSurface` directly.
  - Water next to land is near 0, and water `k` coarse texels away is `k` texels within one step.
  - The cap holds.
  - Land is 0.
  - Distance crosses the seam of a wrapping map.
- New `Surface/SeaLookTests`: the glint's band ends.
- **The contrast rules.** `GroundColorSet.All` is the list of grounds that `GroundLineStylesTests` and `PlaceNameColorsTests` check every line and name against. Add the fully shallow explored sea and the fully shallow unexplored sea to it, as sea, computed from `SeaLook.ShallowTint` with the same mix as the shader. Both rules then cover them with no new test. Update `TheGroundSetHoldsElevenColors` to the new count, and its name.

Run `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~ShoreDistance|FullyQualifiedName~SeaLook|FullyQualifiedName~GroundLineStyles|FullyQualifiedName~PlaceNameColors"` and `python tools/check_scene.py`.

**Pictures:**

- Rotterdam, Scandinavia and Cairo at `middle` and `close`.
- Rotterdam at `closest`, and again with the `turn` that puts the sun in front of the camera. Work that turn out from `MapLight.SunAzimuthDegrees` and `CameraPose.Position`, and write it in the report.
- Rotterdam unexplored at `close`.
- The battle at the Alps, as in Phase 3.

The band must not look like land or like a second coastline. The coastline must stay clear.

**Measure:** the whole set, then `effects-off=glint` and `effects-off=shallow`.

**Remedies, in order:**

1. Read the ripple noise once for the glint and not twice.
2. Lower the glint's band.

**Documents:**

- `doc/ux/map-surface.md`, Terrain and Exploration: the band and the glint beside the ripples. Known Deviations, Light and water: one sentence.
- `doc/architecture-v1.md`, Relief or Lighting: the shore grid.

---

## Phase 6: Waves at the Closest View

**Why.** The user chose gentle wave geometry at the closest view.

**Rules:**

- **The height.** Water vertices rise and fall by the sum of three sines in world units, with wavelengths of 2.3, 3.1 and 4.7 units, fixed directions, speeds of 0.6 to 0.9 units a second, and a total height of at most 0.12 units.
- **The seam.** On a wrapping map the vertices at the two ends of the world must get the same height, or the mesh cracks in the Pacific. Keep the wave vectors in `SeaLook` as data, and on a wrapping map round each one's east-west part so that the world width holds a whole number of its periods (see **Rules for Every Phase**). `TerrainView` passes the rounded vectors as uniforms.
- **Near the coast.** The waves fade out where the water share falls from 0.6 to 0.5, so the coastline stays on flat water.
- **The strength** is full at camera distance 26 or nearer and gone at 36 (`SeaLook.WaveStrength(double distance)`). A hex is 10 units wide on every map, so the band is the same everywhere.
- **What the waves don't change:**
  - **Picking and `DrawnGround`** ignore the waves.
  - **Coins** hover 3.3 units above the ground.
  - **Lines on the sea,** such as ferry routes, lie 0.4 units nearer the camera.
  - **The chunks' boxes** already have a margin of 1 unit.

**Work:**

- **`sea_look.gdshaderinc`:** `float wave_height(vec2 world, float time)` and `vec2 wave_slope(vec2 world, float time)`, the exact derivative of the same sum.
- **`terrain.gdshader`:** in `vertex()`, read the water share with `textureLod(cover, on_map(UV), 0.0).r` and add the wave height. In `fragment()`, tilt the water's normal by the wave slope, scaled by the strength.
- **`TerrainView.SetWaveStrength(double)`** and `LookBands`. `waves` off holds the strength at 0.
- **Before you write the shader,** read the mesh's spacing (`SurfaceMesh`) on both maps and write it down in the report. Wave displacement needs at least 8 vertices along the shortest wave, which is a spacing of 0.29 units or less. Where the spacing is larger, set only the normal and not the height. Decide it from the spacing when the terrain is built, with a uniform such as `wave_height_on` and a function `SeaLook.WaveHeightOn(double spacing)`, not by the map's name, so that every map and battle follows the same rule. Log the spacings and which maps get the height.

**Tests:** in `Surface/SeaLookTests`:

- The wave band's ends: the strength is 0 at distance 36 and beyond and 1 at 26 and nearer.
- `WaveHeightOn` is true at a spacing of 0.29 and false above it.
- On a wrapping world of a few widths, such as the global map's, each rounded wave vector gives the same height at X and at X plus the width, within 1e-9, for 20 points. Compute the height in C# from the same data as the shader.

Run `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~SeaLook"` and `python tools/check_scene.py`.

**Pictures:** Rotterdam and Scandinavia at `closest`, two pictures a few seconds apart. Taking the picture twice gives a different moment. The waves are gentle and never cover the coastline, coins, lines or names. Also the global match at `closest` on a sea hex at 180 degrees of longitude, in the Pacific: no crack, step or line where the world joins.

**Measure:** the closest view in particular, and `effects-off=waves`.

**Remedy:** set only the normal and not the height.

**Documents:** `doc/ux/map-surface.md` (Terrain and Exploration), and `doc/architecture-v1.md`, Heights on the CPU: picking ignores the waves, which are at most 0.12 units high.

---

## Phase 7: Better Shadows and Ambient Occlusion

**Why.** The user chose better shadows and screen-space ambient occlusion where the frame budget allows.

**Rules:**

- **Shadows.** The sun casts `Orthogonal` shadows today (`MapLighting`), one map over the whole reach. Godot ignores blended splits in that mode, and a 4096 atlas and `SoftLow` filtering are already Godot's defaults, so those alone would change nothing. Instead:
  - Use `DirectionalLight3D.ShadowMode.Parallel2Splits` with blended splits (`DirectionalShadowBlendSplits = true`), so that the ground near the camera gets the finer split.
  - A blur of 1.5 (`ShadowBlur`).
  - Soft filtering one step above the default: `RenderingServer.DirectionalSoftShadowFilterSetQuality(SoftMedium)`.
  - Read the atlas size and the filter quality from `ProjectSettings` at start and write them in the report, so the report says what changed.
  - The shadow's reach stays 1.5 times the camera's distance.
  - Tune `ShadowNormalBias` and `ShadowBias` only until the pictures show no acne and no gap under the coins' stems.
- **Ambient occlusion:**
  - The settings: radius 1.2 world units, intensity 1.2, power 1.5, detail 0.5, horizon 0.06, sharpness 0.98, light affect 0 and channel affect 0.
  - Medium quality at half size (`RenderingServer.EnvironmentSetSsaoQuality`). Those are Godot's defaults too, so the call is there for the fade-out below and for the remedies.
  - **The fade-out.** The same call sets the distance from the camera where the occlusion starts and stops fading, 50 and 300 units by default. The close view's ground is 50 to 100 units away and the middle view's several hundred, so the defaults would hide the occlusion almost everywhere. Pass a fade-out beyond the farthest ground in view at the band's edge, from `CameraFootprint.FarthestDistance`, and say the numbers in the report.
  - **Renderer.** Screen-space ambient occlusion needs the Forward+ renderer, which the project uses today (`project.godot` names no other). Where the running renderer is another one (check `RenderingServer.GetCurrentRenderingMethod()`), leave the occlusion off and the shadow changes on, and print one line. Never fail.
  - It is on while the camera's distance is at most `MapLookBands.AmbientOcclusionUntil` times the map's largest distance. Start with 1.0, every view. A radius of 1.2 units is under a pixel at the wide views, so expect the band to shrink when measured.
- **What stays unchanged:**
  - Coins, borders, home lines, the selection and every mark are drawn by emission or unshaded, so their colors don't change.
  - Flat open ground has nothing near it to occlude it, so the palette's colors on flat ground stay. Check that in the pictures.

**Work:**

- **`AgentWars.Presentation/Map/MapLight.cs`:** the shadow numbers as constants.
- **`AgentWars.Presentation/Map/MapLookBands.cs`** (new): the ambient occlusion's numbers and `bool AmbientOcclusionOn(double distance, double maxDistance)`. Later phases put their bands here too, when they aren't about the sea.
- **`MapLighting.AddTo`:** returns a new record `MapLights(DirectionalLight3D Sun, Environment Environment)`.
  - It sets the shadows and the occlusion, and calls the `RenderingServer` settings once.
  - Update its callers: `MapView`, `MatchMap` and `LobbyPreview`.
  - `shadows` off keeps today's settings: `Orthogonal`, no blur, Godot's default filter. `ssao` off never enables the occlusion.
- **`LookBands.Update`:** switches `Environment.SsaoEnabled` when the answer changes.

**Tests:** new `Map/MapLookBandsTests` for the band's ends. In `Map/MapLightTests`, the blur is positive. If the fade-out is worked out in a presentation function, test that it lies beyond the farthest ground of every view in the band.

Run `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~MapLookBands|FullyQualifiedName~MapLight"` and `python tools/check_scene.py`.

**Pictures:**

- The Alps and Cairo at `middle`, `close` and `closest`.
- A live match with coins at `close`: `match=western_europe sides=2 seed=1 view=close`.

Valleys and the feet of trees darken softly. No dark halo shows around coins, names or labels. The occlusion reads the depth buffer, so a coin that writes depth while hovering 3.3 units up can leave a dark rim on the ground behind it. If it does, make the coin's materials stop writing depth, if they still draw correctly, and log it.

**Measure:** the whole set, then `effects-off=ssao` and `effects-off=shadows`.

**Remedies, in order:**

1. Occlusion at low quality.
2. Occlusion only at 50% of the largest distance or nearer.
3. Occlusion only at 25% or nearer.
4. Shadow filtering back to `SoftLow`.
5. Back to `Orthogonal` shadows, which is today's look with the blur.

**Documents:**

- `doc/architecture-v1.md`, Relief, its Lighting bullet: the shadows and the occlusion, with their band. It says the sun "casts orthogonal shadows" today, so change that sentence if the split shadows are kept.
- `doc/ux/map-surface.md`, Terrain and Exploration, the "Both" row: softer shadows and contact shading.

---

## Phase 8: Ground Materials and the Rebalanced Palette

**Why.** The user chose stronger materials that visibly change the ground colors, as a deliberate rebalance of the palette that was deferred in the short visual pass. The classes must stay easy to tell apart.

**The idea.** Each terrain class gets a material: a pattern between a dark and a light color whose mean is the class's palette color. `TerrainPalette` keeps the mean on flat ground, so the legend's chips, the minimap and every chip that reads the palette still match the map.

**The starting palette.** Arctic and land in a Water hex keep their colors, because the pale classes are close to the unexplored land already:

| Class | Today | New mean | Pattern | Strength | Pattern scale (world units) |
|---|---|---|---|---|---|
| Arctic | `D4E3F0` | `D4E3F0` | Snow: soft, large patches, `ROUGHNESS` 0.6, `SPECULAR` 0.25 | 0.08 | 6 |
| Coastal | `A3BB86` | `B9C49A` | Mottle | 0.12 | 2 |
| Desert | `DBAE5E` | `D9B77A` | Streaks: the noise stretched 4 to 1, along each hex's dune direction where one exists, otherwise east to west | 0.16 | 3 |
| Forest | `4C8A43` | `3E6B3A` | Mottle | 0.30 | 1.2 |
| Mountain | `8A7B6A` | `8E8376` | Rock: mottle, plus up to 10% darker on steep slopes | 0.22 | 1.5 |
| Plains | `86B05A` | `A4B46C` | Patches: low-frequency fields | 0.18 | 4 |
| Water (land) | `A9BCCD` | `A9BCCD` | Mottle | 0.08 | 3 |
| Wetlands | `62A383` | `5E8F7A` | Patches, with darker pools where the noise is lowest | 0.28 | 2.5 |

**Rules that the tests hold:**

- **Classes apart.** Every two classes' mean colors differ by a CIE76 ΔE of at least 10, and so does every class against the unexplored land (`E8E4D8`).
- **The mean holds, in linear light.** The shader and the texture's mipmaps average in linear light, so the rule is stated there. The dark color is the mean times `1 − strength` in linear light, and the light one is the mean times `1 + strength`, so the two average to the mean exactly. No channel of the light color may pass 1.0 (none does with the starting values; the largest is Arctic's blue at about 0.94). The test checks both in linear light, within 0.002.
- **Every pattern is a straight function of its noise reads.** A pattern may stretch, turn and scale the texture's coordinates and add reads, but not bend the value (no `smoothstep`, `pow` or threshold), because a bent value no longer averages to the mean at far views. The Wetlands' darker pools are the dark end of its stronger patches, not a separate threshold. The Mountain's darkening on steep slopes is allowed, because flat ground has none.
- **Flat ground keeps the palette's lit color.** Arctic's `ROUGHNESS` 0.6 and `SPECULAR` 0.25 also reflect ambient light over every snow pixel, which would move Arctic toward the unexplored land (they are 14.5 apart). Compare a flat Arctic pixel away from the sun's highlight with the baseline. If any channel moved by more than 3, set Arctic to `ROUGHNESS` 1 and `SPECULAR` 0 like the rest, and log it.
- **The lines and names still read.** Add the dark and light color of every material to `GroundColorSet.All`, so that `GroundLineStylesTests` and `PlaceNameColorsTests` check every line and name against them with no new test. Update the count test.
- **Hints show on their ground.** Each hint's color differs from its terrain's new mean by a ΔE of at least 10. With the starting colors, Dunes on Desert (8.9) and Ice floes on Arctic (8.0) fail and Trees on Forest pass narrowly (11.9, against 28.1 on today's forest), so change the hint colors first, not the ground's.
- **If a rule fails** with the starting values, change the fewest colors by the least, and log each change.

**Work in `AgentWars.Presentation/Map`:**

- **`ColorDifference.cs`:** `static double DeltaE76(RgbColor a, RgbColor b)`, through linear sRGB, XYZ with the D65 white point, and Lab.
- **`GroundPattern.cs`:** an enum of `Mottle`, `Streaks`, `Patches`, `Rock` and `Snow`.
- **`TerrainMaterial.cs`:** a record of `Pattern`, `Strength`, `Scale`, `Roughness` and `Specular`, with `Dark(RgbColor mean)` and `Light(RgbColor mean)` that apply the rule above. The shader gets the strength, not two fixed colors, because it varies the cell's own ground color (see the shader below).
- **`TerrainMaterials.cs`:**
  - `Of(TerrainKind)`.
  - `byte CodeOf(TerrainKind? kind)`: 0 for none, otherwise 1 plus the kind's place in a fixed array in this class, never the enum's number.
  - `All`, in code order.
- **`TerrainPalette.cs`:** the new means. Its comment says that they are the materials' means on flat ground, chosen by the user's rebalance. Add `MaterialKindOf(HexCell, TerrainKind)`, which follows `GroundOf`: land in a Water hex in the tropics takes Coastal.
- **`TileableNoise.cs`** (new, `AgentWars.Presentation/Surface`): move the generator out of `SeaRipples.NoiseTexture` so that `SeaRipples` and the ground's detail share it. `SeaRipples.NoiseTexture()` must give the same bytes as before. Before you move the code, write a test that holds the SHA-256 of today's bytes.
- **`GroundDetail.cs`** (`AgentWars.Presentation/Surface`): `NoiseTexture()`, 256 by 256, from `TileableNoise` with its own waves.
- **`CellLook.cs`:** a last parameter, `TerrainKind? Terrain = null`. It is set wherever `Ground` is a terrain's palette color, and null where it is not: an unexplored hex, off the map, and while T hides the fill.
  - Set it in `MapBoard.LookOf`, `BattleBoard`, `SampleBoard` and `PreviewBoard`. `BattleBoard` paints the cells outside the battle hex in their terrain color with `Explored` false, so they keep their `Terrain` too. `PreviewBoard` mixes a side's color into the ground of its homes, so those cells keep their `Terrain` and the shader varies the mixed color.
  - In `AgentWars.Godot/Play/MapInspection.cs`, the line that paints the fill in the unexplored color also sets `Terrain = null`.
- **`CellLookTable.EncodeColors`:** writes `TerrainMaterials.CodeOf(look.Terrain)` into the alpha of the ground row. Off the map it writes 0.

**Work in `AgentWars.Godot/Terrain`:**

- **`ground_materials.gdshaderinc`:**
  - The uniforms: `ground_detail` (with mipmaps, repeat), `materials_on`, and arrays of 9 for `material_params` (`x` the scale, `y` the pattern, `z` the roughness, `w` the specular) and `material_strength`. Index 0 is unused.
  - `vec3 ground_material(int code, vec3 flat_color, vec2 world, float slope, out float roughness, out float specular)` gives `flat_color` for code 0. For any other code it returns `flat_color * (1.0 + strength * (2.0 * n - 1.0))`, where `n` is the pattern's value from 0 to 1 with a mean of one half. It varies the cell's own color rather than replacing it with fixed colors, so the new-game preview's tinted homes keep their tint, and every class's average is its palette color.
  - The mipmaps average the pattern to its mean at far views, so it does not shimmer.
  - On a wrapping map each pattern's scale is rounded so that the world width holds a whole number of its periods (see **Rules for Every Phase**).
- **`terrain.gdshader`:** read the code from the ground row's alpha and use `ground_material` for the ground. Leave the marks, the coastline and the sea as they are.
- **`TerrainView.Build`:** sets the arrays from `TerrainMaterials.All` and the detail texture. `materials` off sets `materials_on` to 0.
- **The hint colors:** apply the hint rule above, then check them by eye against the new grounds and change the ones that vanish. Log each change.

**Tests:**

- New `Map/ColorDifferenceTests`:
  - White against black is 100 within 0.01.
  - `FF0000` against white is 114.5 within 0.1.
  - The function is symmetric, and a color against itself is 0.
- New `Map/TerrainMaterialsTests`: every rule above that a number can check, and the codes are unique, 0 for null, and below 10.
- `Surface/HintKindsTests`: each hint's color is at least ΔE 10 from its terrain's mean.
- New `Surface/TileableNoiseTests`:
  - The ripple bytes' hash is unchanged.
  - The ground detail's mean is 127.5 ± 2.
  - Its opposite edges join: the difference across the seam is no larger than between neighbors inside.
- **Changed:**
  - `Map/TerrainPaletteTests`: the new means, and the ΔE rule.
  - `Map/CellLookTests`: the code in the alpha.
  - Any test or document that holds an old palette value. Find them with `rg -i "4C8A43|86B05A|A3BB86|DBAE5E|8A7B6A|62A383" --glob "!.spec/**"`. Today that finds `TerrainPalette.cs`, `ColorBlendTests.cs` and `doc/ux/map-surface.md` (Readability, the Coastal color of land in a Water hex).
  - `PreviewBoard`'s tests, if any hold a mixed color.

Run `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~ColorDifference|FullyQualifiedName~TerrainMaterials|FullyQualifiedName~TileableNoise|FullyQualifiedName~SeaRipples|FullyQualifiedName~TerrainPalette|FullyQualifiedName~CellLook|FullyQualifiedName~GroundLineStyles|FullyQualifiedName~PlaceNameColors|FullyQualifiedName~MinimapPainter|FullyQualifiedName~MapBoard|FullyQualifiedName~GroundColors|FullyQualifiedName~MapLight|FullyQualifiedName~ColorBlend|FullyQualifiedName~HintKinds|FullyQualifiedName~PreviewBoard|FullyQualifiedName~BattleBoard|FullyQualifiedName~SampleBoard"` and `python tools/check_scene.py`.

**Pictures:**

- Every place at `middle` and `close`.
- The Alps and Cairo at `closest`.
- Paris unexplored at `close`.
- With T held you can't take a picture, so run a test of `MapInspection` if one exists. Otherwise note it for the review round.
- Open the legend: `match=western_europe sides=2` and a picture with the legend open, if a launch option allows it. Otherwise note it for the review round.
- The new-game screen with its preview (`sides=3 screenshot=$S/p8/new-game.png`, no map option): the homes keep their tint.
- The seam: the global match at `close` on a land hex at 180 degrees of longitude, such as in Chukotka. Find the H3 cell, and name it in the report. No line or step in the pattern shows there.

Put each picture beside its baseline. Every class must be easy to tell from its neighbors, and nothing may look like sea. The borders, the names and the coins must read as before.

**Measure:** the whole set, and `effects-off=materials`.

**Remedies, in order:**

1. One noise read in each pattern.
2. No material at the wide view, by a band in `MapLookBands`.

**Documents:**

- **`doc/ux/map-surface.md`:**
  - Terrain and Exploration: the materials.
  - Known Deviations, The User's Decisions: a new entry, "A rebalanced palette with ground materials", with the table of old and new colors, the user's decision as its reason, and the rule that the classes stay apart.
  - Readability: if an entry there names an old color, update it.
- **`doc/ux/terrain-legend.md`:** the chips still read the palette, so they show the means. Say that the map shows a pattern around them.
- **`doc/ux/minimap.md`,** if it names colors.
- **`doc/ux-specification.md`,** Map Look, Colors and edges: one sentence.
- **`doc/devleopment-plan-godot-v2.md`,** after the G7 table: the paragraph saying that "G7.4 left the map's color palette as it was" gets one sentence saying that G7.1 rebalanced it by the user's decision. Read **Shared Files** first.

---

## Phase 9: Haze Toward the Far Edge

**Why.** The user's "fog styling" is a faint haze toward the horizon. At the fixed tilt of 55 degrees, no sky shows. The ground at the top of the view is about 1.5 times as far from the camera as the ground in the middle, so the haze grows from the middle of the view to its top.

**Rules:**

- **The amount** is `strength × smoothstep(1.0, 1.6, r)`, where `r` is the pixel's distance from the camera divided by the camera's pose distance.
- **The strength** is `lerp(0.05, 0.16, distance / maxDistance)`, so a wider view is hazier.
- **The color** is `MapHaze.Color`, `B9C8D6` on the screen.
- **What gets haze:** the ground and the sea (`terrain.gdshader`), the lines (`ground_line.gdshader`) and the hints (`hint.gdshader`).
- **What doesn't:** coins, stems, names, hex labels and icons, airport, seaport and city marks, order lines, sight lines and playback. Those keep their exact colors, as the UX documents require. The territory border, home dashes and selection inside `terrain.gdshader` keep their colors too.
- **How the shaders apply it:**
  - A lit shader does `ALBEDO *= 1.0 - h` and `EMISSION += haze_linear * h`, so the color on the screen moves toward the haze color whatever the light.
  - In `terrain.gdshader` the marks' emission stays: `EMISSION = mark + haze_linear * h * (1.0 - mark_alpha)`, and `ALBEDO` was already scaled by `1 - mark_alpha`.
  - An unshaded shader mixes its color.
- **Godot's own fog stays off,** because it would also tint the seat colors.

**Work:**

- **`AgentWars.Presentation/Map/MapHaze.cs`:** `Color`, `Strength(double distance, double maxDistance)`, `Amount(double ratio, double strength)`, and the constants.
- **`AgentWars.Godot/Terrain/haze.gdshaderinc`:** the uniforms `haze_color` (linear), `haze_strength` and `haze_pose_distance`, and `float haze_amount(vec3 view_position)`. It uses `VERTEX` in `fragment()`, which is in view space.
- **Include it** in the three shaders.
- **`TerrainView`:** a `RegisterHazeMaterial(ShaderMaterial)` that `HintLayer` calls. `TerrainView.SetShared` already reaches the terrain and the line materials, so let it reach the hint material too. `LookBands` sets the strength and the pose distance each frame, only on change.
- **`haze` off** sets the strength to 0.
- **The background color beyond the map's edge** stays the lit unexplored sea. If the edge of a region shows a seam in the pictures, mix the background toward the haze by the wide view's strength, and log it.

**Tests:** new `Map/MapHazeTests`:

- The amount is 0 at a ratio of 1 or less, and the strength at 1.6 or more.
- It rises with the ratio.
- The strength stays between its ends.

Run `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~MapHaze"` and `python tools/check_scene.py`.

**Pictures:**

- The global match at `wide`, `middle` and `close`.
- Western Europe at `wide` and `close`.
- The Alps at `close` with `turn=90`.

Seat colors on the territory borders and coins at the top of the view must look the same as at the bottom. Compare a border's pixel color in both places with a small Python script that reads the PNG.

**Measure:** the whole set, and `effects-off=haze`.

**Remedy:** none should be needed, because the haze is a few operations per pixel. If it costs more than 0.3 ms, leave it out of the lines first.

**Documents:**

- **`doc/ux/map-surface.md`:**
  - Terrain and Exploration: the haze, and what it leaves out.
  - The table's "There is no gray fog" stays.
  - Known Deviations, Light and water: the haze.
- **`doc/ux-specification.md`,** Map Look: one sentence.
- **`doc/architecture-v1.md`,** Lighting: the haze is drawn by the map's own shaders and not by the engine's fog, and why.

---

## Phase 10: The Slow Frames When a Turn Changes

**Why.** A replay of the fog-off recording has a 99th percentile of 22 to 24 ms at the global wide view, from about four frames of 360 where a turn starts or ends and a new board is drawn ([architecture-v1.md](../doc/architecture-v1.md), A recording that plays). The hints and blocks add work there.

**Reproduce:**

```powershell
$env:AGENT_WARS_SAMPLE_RECORDINGS = "$S/samples"
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~SampleRecordingTests"
& $env:GODOT_PATH --path AgentWars.Godot -- recording=$S/samples/fog-off.agentwars recording-turn=1 measure=$S/p10-before-1.json
```

Run it three times, and three times with `fog-on.agentwars recording-turn=10`. Note `p99_ms` and `worst_ms` of each view.

**Find the cause:**

- Add temporary `Stopwatch` timing around each step of a new board:
  - In `MatchMap.Show`: the units, the looks with their encoding and upload, the hints' `Hide`, the blocks, the marks, the infrastructure, and `MapDetails.SetExplored`.
  - In the replay's turn change: `ReplayScreen.ShowFrame`, and the start of `PlaybackRunner`.
- Print only the steps that take over 2 ms, with `GD.Print`.
- Run the recording once, and list the steps by their cost in the report.
- **Remove the timing before you finish the phase.** Don't commit it.

**Fix the largest causes, in this order of means:**

1. Skip work whose input did not change, by comparing with the last input, as `UnitLayer` already does for coins.
2. Spread the work over frames, with a per-frame cap, as the inspection layer and the names do.
3. Move CPU work, such as encoding or placement, to the thread pool, and apply its result on the main thread. Follow the rules of The Loading Thread in `doc/architecture-v1.md`: no scene-tree call from a worker.

**Done when** the median 99th percentile of the fog-off wide view is at most 16.7 ms, and no turn change takes a frame over 33 ms in three runs. Also measure a live match (`match=global sides=6 seed=1 observe=on`), which must not get worse. If the target is not reached after the two largest causes are fixed, stop. Record the numbers and the causes that remain, and log it.

**Tests:** each fix that changes a presentation type gets a test there, for example that an unchanged board gives no work. Run `dotnet test AgentWars.Presentation.Tests` with a filter on the classes you changed, and `python tools/check_scene.py`.

**Documents:**

- `doc/architecture-v1.md`, A recording that plays: the new numbers and what was changed.
- `doc/devleopment-plan-godot-v2.md`, the G4.5 leftover line "To G7.1 and G7.2: the slow frames where a turn changes": say what was done. Read **Shared Files** first.

---

## Phase 11: Icons on the Game Menu's Entries

**Why.** The reference draws an icon before New game…, Save game…, Load game…, How to play and Quit (`static/index.html` at the tag, lines 89 to 99). `doc/ux/game-menu.md` lists their absence as a deviation.

**The icons,** as 16 by 16 paths in the reference's `chrome-icon` style, which `ChromeIcons.Of` already draws:

| Entry | Path |
|---|---|
| New game… | `M8 3v10M3 8h10`, which is today's `ChromeIcons.Plus` |
| Save game… | `M2.5 2.5h8l3 3v8h-11zM5 2.5v3.5h5V2.5M5 13.5V9.5h6v4` |
| Load game… | `M1.5 4.5h4.5l1.5 1.5h7v7.5h-13z` |
| How to play | `M2.5 3h4.5a1.5 1.5 0 0 1 1.5 1.5V14a1.5 1.5 0 0 0-1.5-1.5H2.5zM13.5 3H9a1.5 1.5 0 0 0-1.5 1.5M13.5 3v9.5H9a1.5 1.5 0 0 0-1.5 1.5` |
| Quit | `M8 1.8v6M4.4 4.3a5 5 0 1 0 7.2 0` |

Copy each path from `git -C ../agent-wars-public show v3.10.3:static/index.html` and not from this table, in case the table has a typo.

**Work:**

- **Read the reference's CSS** for `.game-menu-item` and its `svg`, for the icon's size, its gap to the text, and its color when the entry is disabled. Find it with `git -C ../agent-wars-public grep -n "game-menu-item" v3.10.3 -- static src/renderer`.
- **`ChromeIcons`:** add `Save`, `Load`, `Guide` and `Power`. Name them by what they show, as the file's other icons are named.
- **`GameMenu`:** show the icon before each of the five entries, with the reference's size and gap. A disabled entry's icon is dimmed as its text is.
  - **Every entry the reference doesn't have,** such as Leave match, keeps no icon. Whether its text lines up with the others follows the reference's CSS. Check whether entries without an icon in the reference, if any, are indented.

**Tests:** if the menu's entries come from a presentation model, add the icon to the model and test it. Otherwise the picture is the check. Run `python tools/check_scene.py`.

**Picture:** the menu open is not reachable by a launch option, so start a match, open the menu with the `godot-scene` MCP server if it works, and take a picture. If that does not work, note it for the review round.

**Documents:**

- `doc/ux/game-menu.md`: drop the Known Deviations entry "The entries have no icons", and describe the icons under Information Displayed.
- `doc/devleopment-plan-godot-v2.md`: the G4.2 leftover line about the entry icons says that they are done. Read **Shared Files** first.

---

## Phase 12: Everything Measured, Pictures for the Review, and the Documents

**Measure:**

- The final build three times on each map, with every effect on, against the baseline of Phase 2.
- Each effect that was limited to some views, at its band's edge.
- `python -m tools.measure_busy_map`, which must still pass.

Write the table into `doc/architecture-v1.md`, Measured Frame Times, as a new paragraph and table in the style of The visual pass: the map, the view, the baseline, and the finished milestone.

**Pictures for the review round.** The user has one review round. Make a folder in `$S/review/` with each pair side by side, the baseline on the left and the finished build on the right. Join them with a short Python script using Pillow if it is installed. If Pillow isn't installed, put the pairs next to each other by name.

- Every place at `middle` and `close`.
- The Alps, Paris, Rotterdam and Cairo at `closest`.
- The global match at `wide`.
- Paris unexplored at `close`.
- A battle at the Alps.

Then write a list of what only a person can check:

- The camera's glides on the wheel, Home, the box zoom and an observer's turn.
- The waves moving.
- The glint while the camera turns.
- The legend's chips against the new ground.
- T held over the materials.
- The game menu's icons, if no picture was possible.

The report names the folder and the list.

**Documents:**

- **`doc/architecture-v1.md`,** Map Rendering: Lighting, Terrain Hints, the shore grid, the haze, the materials in the cell textures, and Measured Frame Times.
- **`doc/ux/map-surface.md`:**
  - Read it whole once. Each new element must be described once, in the right section.
  - Known Deviations must hold the user's decisions: the glides, the palette, and the light and water.
  - Not Built Yet must be true.
  - Code Entry Points: the new types.
- **`doc/ux-specification.md`,** Map Look and Camera.
- **`doc/devleopment-plan-godot-v2.md`,** the G7.1 row: built on the date, what it covers, and that the review round follows. The row also lists national and state borders, which are already built, so say so instead of leaving them as open work. Read **Shared Files** first.
- **`AGENTS.md`,** The Project: one sentence that the map has terrain hints, materials, shallow water and waves, shadows, ambient occlusion and haze, and a camera that glides. Read **Shared Files** first.
- **`doc/README.md`:** nothing, unless a document's status changed.
- **`.spec/known-test-failures.md`:** this file doesn't exist and isn't needed here.

## Done When

- Each phase's tests pass, and its pictures were looked at and described.
- Each effect is on in every view where it passes the frame budget, and limited by a logged decision where it doesn't.
- No view is over 16.7 ms at the median 99th percentile because of this milestone, beyond the 0.3 ms allowance where it was already over.
- The documents describe what is built, and the review folder and the list of checks for a person are ready.
