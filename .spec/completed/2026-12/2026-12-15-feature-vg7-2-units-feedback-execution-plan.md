# Execution Plan: Units and Feedback

## Goal

Deliver Milestone G7.2 of `doc/devleopment-plan-godot-v2.md`: final coin tokens with raised unit symbols, stacks, selection, routes, combat and destruction markers, and the map proof's battle view. The milestone also takes the two slow frames that G7.1 left: the first frame at the closest view, and the replay's turn change at the wide view.

Read the decisions log first: `.spec/2026-12-15-feature-vg7-2-units-feedback-decisions.md`. Its `User` rows are binding. In short:

- **Symbols** become true 3D symbols, extruded from the reference's SVG paths. Plan for the cost and for far views: beyond a distance band, a coin falls back to today's flat picture.
- **The coin** keeps the two-coin pile, the colors and the 0.6-hex size. It gets a rounded, lit rim, and the face stays unlit so seat colors stay exact. The count badge stays inside a range of screen pixels.
- **Selection:** the gold ring pulses slowly, a selected stack lifts a little, and the player's own coin under the pointer gets a thin light outline.
- **Routes:** march and ferry lines get a slow dash flow toward their target. Air flights, strikes and missiles arc above the ground, as drafts and in playback. Ground routes stay on the relief.
- **Combat marks:** the reference's lightning bolt and X stay, and animate with a pop-in, a short flash and a pulse. A lost coin flashes, shrinks and sinks, with a small burst of particles made in code. Each of these effects can be switched off for measuring.
- **The battle view:** the map proof's battle (`battle=`) gets the same coin and symbol look, and nothing more. Battle screens stay with G5.
- **Slow frames:** warm up the coin pool, materials and shaders behind the loading screen. Then measure the replay's turn change, and fix only what is safe to fix. Record the numbers of the rest.
- **Order:** the most visible work comes first, and every phase is safe to stop after.

| Phase | Result | Depends on | Size (code and tests) |
|---|---|---|---|
| 1 | Baseline pictures and numbers, a rounded lit rim, and a count badge held to a pixel range | Nothing | Medium, about 400 lines |
| 2 | Symbol geometry in the presentation project: SVG reader, filled region, triangles, extruded mesh data | Nothing | Large, about 800 lines |
| 3 | Extruded symbols on the coins, with the flat picture beyond a distance band | 1, 2 | Medium, about 400 lines |
| 4 | Ring pulse, stack lift and the hover outline | 1 | Medium, about 450 lines |
| 5 | Animated combat and loss marks, and the lost coin's flash, shrink, sink and burst | 1 | Large, about 700 lines |
| 6 | The map proof's coins, battle included, drawn with the match's coin and symbols | 3 (and the stemless stack of 5, or adds it) | Small, about 250 lines |
| 7 | Dash flow on march and ferry lines, and arcs for flights, strikes and missiles | 4 (the stack's lift and the stem's lift, which carry a flying coin) | Large, about 650 lines |
| 8 | The two slow frames: warm-up behind the loading screen, and the replay's turn change | 1, 3, 5 | Unknown until measured |
| 9 | Everything measured together, pictures for the review round, and the documents finished | All above | Small, mostly documents |

Each phase can be committed on its own and leaves the client working. Filming may happen on Friday, December 18. If time runs short, stop after any phase. Phases 1, 2 and 3 matter most for filming. Phase 2 changes nothing on the screen, so it is always safe to land.

## Rules for Every Phase

- **Branch.** Run `git branch --show-current` first. It must print `feature/vG7.2-units-feedback`. If it doesn't, stop and report.
- **Targeted tests only.** Build with `dotnet build` and get no warnings. Then run the tests that the phase names. Don't run whole suites, end-to-end tests or smoke tests. A later stage runs those. Confirm that the build succeeded before you trust a test command.
- **Repeat new tests.** Run each new test class five times, at least twice while another build runs. No test may depend on a short time limit, a fixed wait, the order the tests run in, or another test.
- **Comments.** Every new type and member gets its orienting comment (rule 04) in the same edit, in the style of the files around it (`Purpose`, `When to use`, `Expected outcome`, `Exceptions`). A shader file gets the header lines that `order_line.gdshader` has.
- **File size.** Files stay under 600 lines (rule 09). Today `CameraRig.cs` has 593 lines and `InspectionLayer.cs` 593, so don't add to either. Several phases add to these files: `GameClient.cs` (560), `MatchMap.cs` (531), `UnitLayer.cs` (451), `PlaybackLayer.cs` (437), `CoinStack.cs` (342) and `UnitCoinKit.cs` (260). `MapInput.cs` has 562 lines, so Phase 4's hover call must stay a few lines, and `wc -l` every touched file before you commit. `UnitLayer.cs` takes the badge step, the symbol band, the lift, the hover and the flying lift across Phases 1, 3, 4 and 7, which would pass 600 lines if each were written inline. Put each in its own small class (`StackLifts` is one) and keep the `UnitLayer` side to the calls. New behavior goes in a new type, and those files grow only by the calls into it. Each phase below names the new type.
- **Arguments.** No method takes more than the limit of rule 10. Group values in a record when a method would need more.
- **Where code goes.** The presentation project (`AgentWars.Presentation`) decides what is drawn, where, how big, in what color and at what moment, and has unit tests. The Godot project (`AgentWars.Godot`) only makes meshes, materials and nodes from those answers, and sets values on them. No Godot type goes into `AgentWars.Presentation`.
- **No per-frame allocations.** Build meshes, materials and nodes when a map loads, when a view arrives, or ahead of a playback. Per frame, only set values, and only when they changed (`doc/ux/map-surface.md`, Invariants). A pool that runs short may grow, but never by more than a few nodes in one frame.
- **Seat colors are not lit.** The coin's face, its crescent edge, the stem, territory borders and order lines stay unshaded, so a seat's color shows on the screen as it is. Only the white rim and the symbol's sides are new shading.
- **Godot's own settings.** Set rendering settings from code, never in `project.godot`.
- **Shader errors.** `tools/check_scene.py` runs the client headless, where no shader compiles, so it can't catch a shader error. After every change to a `.gdshader` file, take one windowed picture and read its output for `SHADER ERROR`, `ERROR:` and `WARNING:` lines before you look at the picture.
- **Read the client's output.** Godot exits with 0 after a script error. Run `python tools/check_scene.py` in every phase that changes `AgentWars.Godot`.
- **Look at your pictures.** For each picture that a phase lists: build, take it, open it with the Read tool, and compare it with the same picture from the baseline. Say in your report what you saw.
- **Pictures and measurements are not test suites.** They check the user's decisions (each effect measured, the symbols read at each view), so each phase takes its own. They start the client, but they are not the full, end-to-end or smoke tests of the final stage.
- **Effect switches.** Each new effect that costs frame time gets a value in `LookEffect` (`AgentWars.Presentation/Map/LookEffect.cs`), checked with `LookSwitches.IsOn` where the effect is made. `MapLaunchOptions` already parses the names case-insensitively, so `effects-off=symbols` needs no parser change. Add a case to `MapLaunchOptionsTests` for each new name.
- **One type to a file.** The repository's naming check enforces it. Read `doc/naming-conventions.md` before you name a new type. Run `dotnet test AgentWars.Guardrails.Tests --filter "FullyQualifiedName~Naming"` in every phase that adds a type.
- **Documents.** Each phase updates the paragraphs it makes wrong, in the same change. Phase 9 handles only what needs the whole. Each new look that differs from Electron gets an entry under **Known Deviations**, **The User's Decisions** in its element document, with Electron's look as the contrast.
- **Reference files.** Read them with `git -C ../agent-wars-public show v3.10.3:<path>`. Never change that clone.
- **No plan labels** in code, documents, commit messages or the decisions log (rule 12). Describe the work.
- **Decisions.** When you choose something this plan leaves open, or depart from it, append a row to the decisions log with `Implement the plan` as its stage and `Agent (<your model>)` as its source. Append only.
- **Commits.** Commit only if your run allows it (rule 11). Each phase is one commit. A suggested subject is given at the end of each phase.

## Shared Files

The branch `feature/vG3.7-tactical-battle-rules` (worktree `../agent-wars-godot-map`) ports the tactical battle rules in Core and Host only. It shares the status lines of `README.md`, `AGENTS.md`, `doc/README.md` and `doc/devleopment-plan-godot-v2.md` with this branch. So far it has changed two lines of `AGENTS.md`. It does not change the Godot client. Its plan gives battle screens, the battle header, entry markers, the offer dialog and beat playback to G5.1 and G5.2. Don't build any of them here.

| File | Phase | The whole edit |
|---|---|---|
| `AgentWars.Godot/project.godot`, `doc/README.md` | None | Don't edit them |
| `AGENTS.md` | 1, 3, 5, 7, 8, 9 | The `effects-off` row of the Running the Map table gets the new names. In Phase 9, a few words in The Project's sentence about the map's look |
| `README.md` | 9 | The same few words in the client paragraph's sentence about the map's look, which mirrors `AGENTS.md` |
| `doc/devleopment-plan-godot-v2.md` | 8, 9 | The G7.2 row of the G7 table, and the G4.5 line "To G7.1 and G7.2: the slow frames where a turn changes" |

Before you edit `AGENTS.md`, `README.md` or the development plan, read what the other branch changed in them, without changing that worktree:

```powershell
git -C ../agent-wars-godot-map diff $(git -C ../agent-wars-godot-map merge-base origin/main HEAD) -- AGENTS.md README.md doc/devleopment-plan-godot-v2.md
```

Don't touch the lines it changes. If you must, stop and report it as a question.

## Pictures and Measurements

### Taking a Picture

Run these from the repository root in PowerShell after `dotnet build`. `$S` is your own scratch folder, never a folder in the repository. Each run of this plan may be a different agent with a different scratch folder, so the baseline pictures that later phases compare with go to one fixed folder outside the repository instead:

```powershell
$B = Join-Path ([IO.Path]::GetTempPath()) 'agent-wars-g72-baseline'
```

If `$B` is missing in a later phase (a reboot or a cleanup can remove it), compare with the same picture taken in your own build with `effects-off=rims,symbols,markmotion,lostcoins,routeflow,warmup` (the names that exist by then), and say in your report that you did. The badge's size has no switch, so say that the badge in such a picture is the new one.

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
& $env:GODOT_PATH --path AgentWars.Godot --resolution 1600x900 -- match=western_europe sides=3 seed=1 view=close matches=$S/matches screenshot=$S/p1/home-close.png
```

The human's opening units of this match (seed 1) stand in southern Germany: a pile of two, another pile of two, an armor coin and an air coin, as in the picture the planning agent took. These are the standard pictures. Name each `<name>.png` in a folder for the phase:

| Name | Options after `--` | Shows |
|---|---|---|
| `home-wide` | `match=western_europe sides=3 seed=1 view=wide` | Coins at the widest view, the flat symbols' band |
| `home-middle` | `match=western_europe sides=3 seed=1 view=middle` | Coins at the middle view |
| `home-close` | `match=western_europe sides=3 seed=1 view=close` | Piles, the badge, the rim, symbols |
| `home-closest` | `match=western_europe sides=3 seed=1 view=closest` | The largest coins |
| `home-turned` | `match=western_europe sides=3 seed=1 view=close turn=120` | Coins, symbols and the badge with the camera turned |
| `global-wide` | `match=global sides=6 seed=1 observe=on view=wide` | Many small coins, mirrored AI symbols |
| `global-close` | `match=global sides=6 seed=1 observe=on view=close` | Mirrored AI symbols up close |
| `replay-close` | `recording=$S/samples/fog-on.agentwars recording-turn=5 view=close` | A replay's coins and last-seen markers |
| `battle` | `map=western_europe battle=831f9dfffffffff view=close` | The proof's battle with sample coins |
| `proof-close` | `map=western_europe view=close look=831f9dfffffffff` | The map proof's sample coins |

Write the sample recordings once in each run that needs them, as `AGENTS.md`, Running the Map, says:

```powershell
$env:AGENT_WARS_SAMPLE_RECORDINGS = "$S/samples"
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~SampleRecordingTests"
```

`screenshot=` can't catch the middle of an animation, a hover or a draft. Each phase says how it checks those. When it says "drive the running game", you may use the `godot-scene` MCP server (its `godot_catalog` and `godot_call`), which can run code in a running client of this repository and take a picture. If that doesn't work, put the check on the **Review List** in Phase 9 and say so in your report.

### Measuring Frame Times

The target is a 99th percentile of at most 16.7 ms. This machine (a GTX 1060) is noisy: runs of the same build differ by more than most effects cost. So **decide on averages, and compare in the same build** with `effects-off=`.

1. Check with `Get-CimInstance Win32_Process` that no other Godot, Electron or test program is running. If another session's program runs, wait. Never stop a program you didn't start.
2. Take turns: on, off, on, off, on, off, all in the same build:

   ```powershell
   & $env:GODOT_PATH --path AgentWars.Godot -- match=global sides=6 seed=1 observe=on matches=$S/matches measure=$S/p3-on-global-1.json
   & $env:GODOT_PATH --path AgentWars.Godot -- match=global sides=6 seed=1 observe=on matches=$S/matches effects-off=symbols measure=$S/p3-off-global-1.json
   ```

   For Western Europe use `match=western_europe sides=2`. Each file holds `views.<name>` with `p99_ms`, `average_ms` and `worst_ms` for `wide`, `middle`, `close` and `closest`.
3. Compare the **median of the three averages** for each view first, then the median of the three 99th percentiles.

**When an effect passes.** In each view, the effect adds at most 0.3 ms to the median average, or the median 99th percentile with the effect is at most 16.7 ms.

**When it doesn't.** Apply the phase's remedies in order, measuring after each. If none is enough, keep the effect only in the views where it passes, by its distance band in its presentation class. Log the numbers as a decision. Never change a zoom limit, and never drop another feature, to pass.

---

## Phase 1: The Baseline, a Rounded Lit Rim, and the Badge's Size

**Why.** The user kept the coin's size, colors and two-coin pile, and asked for a rounded, lit rim and a badge that stops growing with the coin. Today the rim is a flattened `TorusMesh`, drawn unshaded. The badge is a `Label3D` with a world pixel size, so at the close view it is about two thirds of a coin high. Electron draws `bold 13px` at every zoom.

**Before any code: the baseline.**

- Take every standard picture into `$B` (see Taking a Picture). Later phases and Phase 9 compare with it. If `$B` already holds pictures from an earlier run, leave them.
- Take no baseline measurement. Every effect is measured against `effects-off=` in the same build, so a measurement of the old build adds nothing.

**The rim's shape.** A ring turned around the coin's axis (a lathe), whose cross-section is a quarter round:

- It runs from the face at 0.86 of the radius, up over a crown, and down to the coin's side at the full radius.
- The crown rises 0.06 local units above the face. The coin is 0.35 thick and 1.6 in radius in local units, before `CoinScale`.
- 48 segments around, and 6 steps along the profile. Each vertex has a smooth normal.
- **Where it sits.** Today's torus node stands at height `Thickness` and turns about its own origin, while the body turns about its middle, so on the tipped coin the torus is a little off the face. Build the new rim the way `UnitCoinKit.BuildEdge` builds the edge: with `faceHeight` = `Thickness / 2`, and place its node at the body's position (in the constructor and in `Layout`), so that it turns with the body and lies on the face. Don't also lift the node to `Thickness`, or the rim floats a coin's thickness above the face. Today's torus keeps its own placement for `effects-off=rims`.

**Work in `AgentWars.Presentation/Surface`:**

- `CoinRim.cs`, a static class:
  - `Positions(double radius, double faceHeight)`, `Normals()` and `Indices()`, in the style of `CoinEdge`.
  - The constants `InnerShare` (0.86), `Crown` (0.06), `Segments` (48) and `ProfileSteps` (6).
- `CoinBadgeSize.cs`, a static class:
  - `const double ReferencePixels = 13`, `MaxPixels = 20`, and `CoinShare = 13.0 / 36.0`, Electron's 13 px badge on its 36 px marker.
  - `double Pixels(double coinPixels)` returns `clamp(coinPixels * CoinShare, 13, 20)`.
  - `double CoinPixels(double distance, double viewportHeight)` returns the screen diameter of a coin at the camera's target. A coin is `2 * TokenStem.DrawnRadius` world units, and a world unit at distance `d` is `viewportHeight / (2 * d * tan(FieldOfViewDegrees / 2))` pixels.
  - `double LabelPixelSize(double badgePixels, int fontSize, double viewportHeight)` gives the `PixelSize` of a fixed-size `Label3D` whose `fontSize` font pixels cover `badgePixels` on the screen. Read `NameTextSize.PixelSize` first: the names are fixed-size labels and already solve the same sum.
  - `int Step(double badgePixels)` rounds to whole pixels, so the labels are written only when the step changes.

**Work in `AgentWars.Godot/Terrain`:**

- **`UnitCoinKit`:** add `ArrayMesh BeveledRim`, built from `CoinRim`. Add `RimLitOf(RgbColor color, float alpha)`: a shaded `StandardMaterial3D` with the rim color, roughness 0.45, metallic 0 and `DisableReceiveShadows = true`. It keeps the rim's transparency rule and its `RenderPriority` (`MapDrawOrder.CoinBodies`), so the names still lie under the coins. Keep `Rim` and `RimOf` for `effects-off=rims`.
- **`CoinStack`:** when `LookSwitches.IsOn(LookEffect.Rims)`, each coin's rim uses `BeveledRim` with no Y scale and `RimLitOf`. Otherwise it uses today's torus and material. Decide this once, in the constructor.
- **The badge and the credits sign:** make both labels `FixedSize = true`. Add `CoinStack.SetLabelPixelSize(float pixelSize)`. `UnitLayer` gets `SetBadgeSize(double distance, double viewportHeight)`, called from the place where `MatchMap` calls `_units.Face` each frame. It computes `CoinBadgeSize.Step(Pixels(CoinPixels(...)))` and walks the pool only when the step or the viewport height changed. A stack that `Take` adds to the pool gets the current size when it is made. The credits sign keeps its size relative to the badge (today 0.0243 against 0.0226).
- **The parent's scale.** A fixed-size label may still take the parent's scale (`Root.Scale = CoinScale`). Check it on a picture. Crop the badge in `home-close` and `home-wide` and measure its digit height in pixels. A bold digit is about 0.72 of the font's pixel size. If the badge is `CoinScale` times too big, divide by `CoinScale` in `SetLabelPixelSize` and say so in a comment.
- **Effect switch:** add `Rims` to `LookEffect`. Its orienting comment speaks of the terrain, lighting and camera only, so widen it to the map's look, units included.

**Tests** in `AgentWars.Presentation.Tests/Surface`:

- `CoinRimTests`:
  - Every vertex lies between 0.86 and 1.0 of the radius from the axis.
  - The highest vertex is at the face plus `Crown`, and the lowest at the face.
  - Normals have unit length and point away from the axis or up.
  - The ring closes: the first and last segments share their vertices, or the indices wrap.
- `CoinBadgeSizeTests`:
  - The clamp at both ends.
  - Electron's ratio in between.
  - `CoinPixels` against a hand-worked distance.
  - `LabelPixelSize` against `NameTextSize.PixelSize` for the same values.
  - `Step` changes only at whole pixels.

Run `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~CoinRim|FullyQualifiedName~CoinBadgeSize|FullyQualifiedName~MapLaunchOptions"` and `python tools/check_scene.py`.

**Pictures:** every `home-*` picture, `global-wide` and `global-close`, into `$S/p1/`. Check these:

- The rim reads as rounded, with a lit and a darker side, and lies on the face at `turn=120` too.
- The face's color is unchanged: sample one face pixel in `home-close` against the baseline, and it must not differ by more than 2 in any channel.
- The badge's font is 13 px in `home-wide` and at most 20 px in `home-closest`. Measure the digit's height and divide by 0.72: a 13 px font has digits about 9 px high.
- In `global-wide`, where a coin is smaller than its badge, the badges must not hide the coins they count. If they do, keep the 13 px floor (it is Electron's size), log what you saw as a decision, and put the wide view's badges on the Review List.

**Measure:** three alternating runs of `effects-off=rims` on and off, global only. A lit rim adds a few draw calls' shading and should pass at once.

**Documents:**

- `doc/ux/map-surface.md`, Units: the rim and the badge's size.
- Its Known Deviations, under The User's Decisions: a new entry, "A rounded, lit rim and a badge of 13 to 20 px", with Electron's flat 36 px marker and `bold 13px` badge as the contrast.
- Its entry "Coins face the camera" says the count grows with the zoom. Correct it.
- `doc/ux-specification.md`, Tokens and stacks: one sentence about the rim.
- `doc/architecture-v1.md`, the Tokens and stacks paragraph: `CoinRim` and the badge's fixed size.
- `AGENTS.md`: add `rims` to the `effects-off` row.

**Commit:** "Give the coins a rounded lit rim and hold the count badge between 13 and 20 pixels".

---

## Phase 2: Symbol Geometry from the Reference's SVGs

**Why.** The extruded symbols need the filled shape of each SVG as triangles. This phase builds that, and its tests, with no change on the screen.

**The inputs.** `AgentWars.Godot/Assets/Units/*.svg` are the reference's six symbols (they differ only in line endings). They hold:

- `air`, `armor`, `infantry`, `missile` and `naval`: one `<path fill-rule="nonzero">` each, with `viewBox="-2 -2 52 52"`. They use only the absolute commands `M`, `L`, `H`, `V`, `Q`, `C` and `Z`. Coordinate sets repeat after a command with no letter (`missile.svg`'s `L` has many pairs, and `Q` repeats too). By SVG's rule, the pairs that follow an `M`'s first pair are line points: `air.svg` starts `M46.09 24.28 39.09 26.58`, and `naval.svg` has such a subpath too.
- `mixed`: four `<rect>` elements with `rx="2"`, two of them with `transform="rotate(a,cx,cy)"`, and `viewBox="0 0 40 40"`. It has XML comments and `fill="white"`.
- The files' other attributes (`xmlns`, `width`, `height`, `fill`) and comments draw nothing different, so the reader ignores them.

**Getting the files to the presentation project.** Embed them from where they are, without copying them. In `AgentWars.Presentation.csproj`, beside the flags:

```xml
<EmbeddedResource Include="..\AgentWars.Godot\Assets\Units\*.svg" LogicalName="units/%(Filename)%(Extension)" Link="Style\Units\%(Filename)%(Extension)" />
```

Read them the way `FlagAtlas` reads `flags.json` (`GetManifestResourceStream`). The decisions log already holds this choice, so don't log it again.

**The geometry library.** `NetTopologySuite` 2.6.0 already ships with the core, through `pocketken.H3`, and has its section in `THIRD-PARTY-NOTICES.md`. Add a direct `<PackageReference Include="NetTopologySuite" Version="2.6.0" />` to `AgentWars.Presentation.csproj`, so the code doesn't depend on another package's dependency. The version must stay the same, so the license text and the section stay. One sentence does change: `THIRD-PARTY-NOTICES.md`, section NetTopologySuite, says "This work does not call its polygon functions." Say instead that the presentation project calls its union, polygonizer and triangulator to build the unit symbols' meshes. Run `dotnet test AgentWars.Guardrails.Tests --filter "FullyQualifiedName~Notices"` to confirm. These are the parts to use:

- `UnaryUnionOp`, which nodes line work.
- `Polygonizer` (`NetTopologySuite.Operation.Polygonize`).
- `InteriorPoint`.
- `ConstrainedDelaunayTriangulator` (`NetTopologySuite.Triangulate.Polygon`), which takes polygons with holes.

**Work in a new folder `AgentWars.Presentation/Symbols`** (namespace `AgentWars.Presentation.Symbols`):

- **`SymbolOutline.cs`,** an immutable record: `string Name`, `(double MinX, double MinY, double Width, double Height) ViewBox`, and `ImmutableArray<ImmutableArray<(double X, double Y)>> Contours`. Each contour is closed, flattened, and in SVG coordinates.
- **`SymbolSvgReader.cs`,** static. `SymbolOutline Read(string name, string svgText)`:
  - Parse with `System.Xml.Linq`. Read `viewBox`. For each `path`, parse `d`. For each `rect`, make a rounded rectangle with quarter circles for `rx`, of 8 steps each, then apply `rotate(a,cx,cy)` when present.
  - Flatten `Q` and `C` curves by subdividing until the chord's deviation is under 0.05 SVG units, with at most 64 steps a curve.
  - Throw `FormatException`, naming the file and the piece, for anything else. That covers any other element or command, a relative command, a `transform` other than `rotate`, and any `fill-rule` other than `nonzero` or none. The six files never trigger it. A new file that does fails its test instead of drawing wrong.
  - Parse numbers with `CultureInfo.InvariantCulture`.
- **`SymbolRegion.cs`,** static. `Geometry Filled(SymbolOutline outline)` returns the area that SVG's nonzero rule fills, as a `Polygon` or `MultiPolygon`:
  1. Make each contour a closed `LineString`, and node them all with `UnaryUnionOp.Union` of the `MultiLineString`.
  2. Polygonize the noded lines into faces.
  3. For each face, take `InteriorPoint` and compute its winding number over the **original** contours with a function of its own, `WindingNumber(contours, x, y)`, using the standard crossing rule.
  4. Keep the faces whose winding number is not 0, and union them with `UnaryUnionOp`.

  This is exact for overlaps (the mixed symbol's bars), holes (a contour wound the other way) and islands inside holes. Put `WindingNumber` in its own public static class, `SymbolWinding.cs`, so that the tests can call it. The presentation project has no `InternalsVisibleTo`, so don't add one for this.
- **`SymbolMeshData.cs`,** an immutable record: `ImmutableArray<(double X, double Y, double Z)> Positions`, `ImmutableArray<double> Shades` (one for each position, from 0 to 1) and `ImmutableArray<int> Indices`.
  - **Winding.** "Counter-clockwise" is easy to read two ways here, so use this rule: for each triangle `a, b, c`, `(b.X - a.X) * (c.Z - a.Z) - (c.X - a.X) * (b.Z - a.Z)` is above 0. Seen from +Y, with +Z down the picture as on the coin, that is clockwise on the screen, which Godot draws as a front face. Phase 3's material disables culling anyway, as `SymbolOf` and `EdgeOf` do, so a mistake here can't hide the symbol. Every phrase "counter-clockwise from +Y" below means this rule.
  - **Order.** The side quads' indices come first and the top face's last. A see-through last-seen marker is drawn with plain alpha blending and no depth pre-pass, so the order inside the mesh decides what covers what, and the top must cover the sides.
- **`SymbolRelief.cs`,** static. It extrudes a filled region into the coin's local space:
  - **Placement.** SVG (x, y) maps to local X = `(x - centerX) / viewBoxWidth * Size` and Z = `(y - centerY) / viewBoxHeight * Size`. `Size` is `TokenPlacement.Radius * 1.8`, the flat quad's size today. Check in Phase 3 that +Z is the picture's downward direction on the quad (`QuadMesh` with `Orientation = Y`).
  - **The top face** is the triangles of `ConstrainedDelaunayTriangulator.Triangulate(filled)`, at height `Height` (0.10 local units, about a third of the coin's thickness), with shade 1. Make each triangle counter-clockwise from +Y by its signed area.
  - **The sides.** Coins face the camera exactly (`TokenStem`'s comment), so straight sides would never show. Like the coin's crescent edge (`CoinEdge`), the sides are swept. Each ring of the filled region (shell and holes) goes from its top copy at `Height` to a bottom copy at height 0.005, moved by `(0, 0, Sweep)` with `Sweep` = 0.08. On a camera-facing coin that puts a band on one side of every shape, which reads as raised. Read `CoinEdge.Positions` and use the same direction its crescent falls. If the picture in Phase 3 shows the band on the wrong side, flip the sign and log it.
  - **Side shades.** Each side quad's shade is `0.55 + 0.30 * max(0, dot(n, L))`, where `n` is the outward normal of its edge in the XZ plane and `L` is the light's direction in the coin's plane, toward the upper left of the picture, normalized `(-0.6, 0, -0.8)`. Each quad has its own four vertices, so the shades stay flat.
  - **`SymbolMeshData Build(SymbolOutline outline, bool mirrored)`.** Mirrored negates the outline's X before the region is filled and extruded, and the winding rule above then holds as for the plain mesh, so the mesh needs no negative scale. Don't mirror the finished plain mesh instead: its side shades would mirror too, and a mirrored AI symbol would be lit from the upper right while the human's is lit from the upper left on the same screen.
  - The constants `Height`, `Sweep` and `Size`.
- **`UnitSymbols.cs`,** static and lazily cached. `SymbolMeshData Mesh(string name, bool mirrored)` reads the embedded file and builds once for each name and direction. `ImmutableArray<string> Names` lists the six. Use `Lazy<T>` or `ConcurrentDictionary`, because Phase 8 may build these on a worker.

**Tests** in `AgentWars.Presentation.Tests/Symbols`:

- **`SymbolSvgReaderTests`:**
  - Each of the six files reads with no exception.
  - `M L H V Z` on a square gives its four corners.
  - Repeated pairs after `L` give more lines.
  - A `Q` and a `C` flatten within 0.05 of the true curve at their middle.
  - A rotated rounded `rect` keeps its area within 1% of `w*h - (4 - pi) * rx^2`.
  - A relative command, an `ellipse`, a `scale` transform and `fill-rule="evenodd"` each throw `FormatException`.
- **`SymbolRegionTests`:**
  - **The nonzero rule, on all six files.** On a 200 by 200 grid over the view box, every grid point that lies more than 0.05 from every contour is inside `Filled` exactly when `WindingNumber` of the raw contours is not 0. This compares two independent answers.
  - **Hand-made cases:** two overlapping squares wound the same way give their union. A square with an inner square wound the other way gives a hole. An inner square wound the same way gives no hole.
  - **The mixed symbol** is one polygon, because its bars overlap.
- **`SymbolReliefTests`:**
  - The top face's triangle area equals the filled region's area (scaled to local units) within 1e-6 relative.
  - Every top triangle is counter-clockwise from +Y.
  - The number of side quads equals the number of ring segments.
  - Every vertex lies inside the `Size` square, widened by `Sweep`.
  - Shades lie between 0.55 and 1.
  - The top face's indices all come after the sides' indices.
  - A mirrored mesh has the plain mesh's top-face positions with X negated, its triangles follow the winding rule, and a side quad whose edge faces the light has the same shade in both meshes (the light does not mirror).
  - The same input gives the same output twice.
- **A size budget.** Each symbol's mesh has at most 3,000 triangles. Print each count in the test's output and in your report. Phase 3 needs them.

Run `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Symbols"`, `dotnet test AgentWars.Guardrails.Tests --filter "FullyQualifiedName~Naming|FullyQualifiedName~Notices|FullyQualifiedName~ProjectReference"`.

**Documents:**

- `doc/licensing-and-data-v1.md`: the sentence "The port does not use the polygon functions that need it (settled in G2.2)" becomes true only for the core. Say that the presentation project uses NetTopologySuite's union, polygonizer and triangulator to build the unit symbols' meshes.
- `THIRD-PARTY-NOTICES.md`: the one sentence named above.
- `doc/architecture-v1.md`: one sentence in the presentation project's folder list, for `Symbols`.

**Commit:** "Build triangle meshes of the unit symbols from the reference's SVG files".

---

## Phase 3: Extruded Symbols on the Coins

**Why.** The user chose true 3D symbols, knowing that they cost geometry and that small details break up at far views. So the extruded symbol shows only where a coin is big enough on the screen, and the flat picture shows elsewhere.

**The band.** `SymbolDetail.cs` in `AgentWars.Presentation/Surface`:

- `bool Raised(bool wasRaised, double coinPixels)`, with hysteresis: on at 44 px or more, off below 36 px, and otherwise as before.
- `coinPixels` comes from `CoinBadgeSize.CoinPixels`.

At 1,080 px of height that is on at a camera distance of about 180 or nearer. Log the distances for both maps.

**Work in `AgentWars.Godot/Terrain`:**

- **`UnitCoinKit`:**
  - The union, polygonizer and triangulator take time, and the first raised view must not stop the picture for them. Start `UnitSymbols` building its 12 `SymbolMeshData` values on the thread pool when the kit is made (`Task.Run`, which `UnitSymbols`' thread-safe cache allows). Until that task has finished, the band stays off and the flat pictures show. Log any failure of the task with `GameLog` and keep the flat pictures.
  - Build 12 `ArrayMesh` values (six names, two directions) from that data on the main thread, with positions, colors from the shades, and indices, the first time the band turns on after the data is ready, or in Phase 8's warm-up.
  - Add `ReliefOf(RgbColor glyph, float alpha)`: unshaded, `VertexColorUseAsAlbedo = true`, `CullMode = Disabled`, `AlbedoColor` the glyph color with the alpha rule of `SymbolOf`, the same transparency rule as the coin's parts (`Make`'s: a depth pre-pass when solid, plain alpha when see-through), and `RenderPriority = MapDrawOrder.CoinSymbols`. The top face's shade is 1, so the top shows the glyph color exactly.
- **`CoinStack`:**
  - Add a `MeshInstance3D Relief` beside `Symbol`, placed by the same `PlaceSymbol`, at the face with no extra lift. The mesh starts at height 0.005.
  - `Set` picks the mesh by symbol name and direction, and keeps the mixed symbol's half scale as a positive uniform scale.
  - `SetRaised(bool raised)` shows `Relief` or `Symbol`, and writes nothing when the value is unchanged.
- **`UnitLayer`:** keep the band's state. When `SymbolDetail.Raised` changes, walk the pool once, as in Phase 1's badge step. A stack taken from the pool gets the current state.
- **The effect switch:** add `Symbols` to `LookEffect`. When it is off, the band is always off.

**Check the placement first.** Before you look at the band, temporarily show both `Symbol` (tinted red) and `Relief` on one stack, and take `home-closest`. The relief's top must cover the flat picture's shape, with the side band on the lower side of the picture, where the coin's crescent is. Fix the sign of Z or of `Sweep` if not, and log it. Remove the temporary code before you commit.

**Tests:**

- `SymbolDetailTests`: on, off, and the hysteresis both ways.
- Add the `symbols` case to `MapLaunchOptionsTests`.

Run `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~SymbolDetail|FullyQualifiedName~MapLaunchOptions"` and `python tools/check_scene.py`.

**Pictures:** every standard picture except `battle` and `proof-close`, into `$S/p3/`. In each, say whether the symbols read:

- `home-close`, `home-closest` and `home-turned`: raised symbols, white on top, with a shaded band. The tank's wheels and the airplane's tail are still clear.
- `home-middle`: whichever the band gives. If raised, the details must still read. If they break up into specks, raise the band's limits to 56 and 48 px, and log it.
- `home-wide` and `global-wide`: flat pictures, unchanged from the baseline apart from Phase 1's rim and badge.
- `global-close`: mirrored AI symbols raised, with the band on the same side of the screen as the human's.
- `replay-close`: the last-seen markers' symbols see-through like their coins.

**Measure:** `effects-off=symbols` on and off, three alternating runs, on both maps. Report the triangle counts from Phase 2 and the number of coins in view. Remedies, in order:

1. Merge each symbol's side quads to share vertices where the shade is equal.
2. Simplify the filled region with `TopologyPreservingSimplifier` at 0.15 SVG units before triangulating, and check that the pictures still read.
3. Lower the band's limits, so the relief shows only at the close and closest views.

**Documents:**

- `doc/ux-specification.md`, Tokens and stacks: the sentence "The face is flat and clean: no texture, shine or engraving competes with the symbol." becomes this: the face is clean, with no texture or shine, and the white symbol stands raised on it at the nearer views and lies flat at the far ones. Also correct the line in Decisions that describes the coins, with the date December 15, 2026 and the user's choice.
- `doc/ux/map-surface.md`, Units: the raised symbol and its band. Known Deviations, The User's Decisions: "Raised symbols", with Electron's flat SVG as the contrast. The entry "Coins are solid and have a stem" gains half a sentence.
- `doc/architecture-v1.md`, Tokens and stacks: `SymbolRelief`, the band and the 12 shared meshes.
- `AGENTS.md`: `symbols` in the `effects-off` row.

**Commit:** "Raise the unit symbols from the coins at the nearer views".

---

## Phase 4: Ring Pulse, Stack Lift and the Hover Outline

**Why.** The user chose all three. Electron's selection is a static ring, so each is a deviation.

**The numbers,** in `AgentWars.Presentation/Surface`:

- `SelectionMotion.cs`, static:
  - **The pulse.** `RingAlpha(double seconds)` is `0.775 + 0.225 * sin(2 pi t / 1.6)`, so 0.55 to 1.0. `RingScale(double seconds)` is `1.04 + 0.04 * sin(2 pi t / 1.6)`. Both use one clock.
  - **The lift.** `LiftHeight(double sinceChange, bool selected)` rises from 0 to `Lift` = 0.6 world units over 0.15 s with an ease-out cubic when selected, and falls back the same way when deselected. It is continuous: a change in the middle starts from the current height. Give it the height at the change as a parameter, or keep a small record `StackLift(double FromHeight, bool Selected, double Since)` with `HeightAt(now)`. Choose one and log it.
- `HoverOutline.cs`, static:
  - **The colors.** A dark hairline `#1A1F28` at 70% from 1.00 to 1.05 of the drawn radius, and a light band `#FFF6D6` from 1.05 to 1.13. The white rim needs the dark line to separate the light band from it.
  - `bool Shows(MapBoard board, UnitPile pile, SeatId? seat)` is true when the seat is not null, the pile holds at least one unit of that seat, and the pile is not a last-seen marker. An observer has no seat and sees no outline.
  - Put the colors in constants that the tests read.

**Work in `AgentWars.Godot/Terrain`:**

- **The ring.**
  - Make `UnitCoinKit.SelectionMaterial` alpha-blended, and check on a picture that the coins still cover it.
  - A new small class `SelectionPulse` owns the clock. Each frame while any ring shows, it sets the shared material's alpha and the ring's scale.
  - Scale each visible ring through `CoinStack`, or scale the shared mesh if you can do it without breaking the rings that don't show. Pick one, and log it.
  - When no ring shows, it writes nothing.
- **The lift.**
  - `CoinStack` gets `float Lift`.
  - `UnitLayer.PutOnGround` adds it to the root's height, and the ring keeps its place on the ground by subtracting it.
  - Give `TokenStem.Of` a `lift` parameter (a new overload, with tests), so that the stem reaches the lifted coin. `TokenStem.Of` works the stem's top out from the ground, not from the root's height, so every caller must pass the stack's lift: `UnitLayer.Face`, `UnitLayer.PutOnGround`, and the lift's own updates each frame.
  - Phase 7 carries a flying coin with the same `Lift`, so keep it a plain height above the resting place that any caller may set, not something only selection writes.
  - `UnitLayer` animates the lifts with a small class `StackLifts`, which keeps the stacks that are moving and updates only those each frame.
  - `PickCoin` uses the root's real position, so it already follows. Check it.
  - Check that the dice chips' anchor (the `screenOf` given to `DiceChipLayer`) follows the lifted coin.
- **The hover outline.**
  - `UnitCoinKit` gets an annulus mesh built from `HoverOutline`'s radii, two rings in one mesh with vertex colors, and an unshaded material at `MapDrawOrder.CoinBodies`.
  - `CoinStack` gets one outline node for each coin, at the coin's face plane, turned with the coin and hidden by default.
  - `MapInput` already has `_pointer = new MapHover(rig, scene, units.PickCoin)`. `MapHover.Changed` fires only when the hex changes, not when `Coin` does, so compare `_pointer.Coin` with the last value after each `_pointer.Update`. When the coin under the pointer changes, call `UnitLayer.ShowHover(HexCell? cell)`, which shows the outline only on a stack for which `HoverOutline.Shows` is true. Call it again when a new board or moment is shown, because the pool's stacks may then hold other piles.
  - Hide it during playback and while the pointer is over the interface. Read how `MapHover` already decides this.
- **No effect switch.** These cost nothing in a measurement, which selects nothing and moves no pointer. Log it.

**Tests:**

- `SelectionMotionTests`: the pulse's range and period, the lift's ends, a reversal in the middle that starts from the current height, and no overshoot.
- `HoverOutlineTests`: own pile, enemy pile, a mixed pile with one own unit, a last-seen marker, and an observer.
- `TokenStemTests`: the lift lengthens the stem by exactly the lift.

Run `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~SelectionMotion|FullyQualifiedName~HoverOutline|FullyQualifiedName~TokenStem"` and `python tools/check_scene.py`.

**Pictures and checks:**

- `select=` works only in the map proof. Drive the running game to select the home pile and to hover the armor coin, and take pictures. Look for these: the ring on the ground under a lifted stack, the stem reaching the coin, the outline separated from the white rim by the dark line, and a pulse visible between two pictures 0.8 s apart.
- If you can't drive it, put it on the Review List.
- Take `home-close` before your first change of this phase and again at its end. With no selection, the two must match.

**Documents:**

- `doc/ux/selection-model.md`: the pulse, the lift and the hover outline, and a Known Deviations entry for each.
- `doc/ux/map-surface.md`, Selection, Scale, Names and Lines: the ring's pulse and the lift.
- `doc/ux/input-map.md`, if it describes hovering a coin: one sentence.

**Commit:** "Pulse the selection ring, lift selected stacks and outline the player's coin under the pointer".

---

## Phase 5: Animated Combat Marks and Lost Coins

**Why.** The user kept Electron's bolt and X and asked for a pop-in, a short flash and a pulse, and for a lost coin that flashes, shrinks and sinks, with a burst of particles made in code.

**The marks.** `MarkMotion.cs` in `AgentWars.Presentation/Playback`, static, all from the seconds since the mark first showed:

- `Scale(t)`: from 0 to 1.18 at 0.12 s with an ease-out, back to 1.0 at 0.24 s, then `1 + 0.05 * sin(2 pi (t - 0.24) / 0.8)`.
- `FlashAlpha(t)`: 0.9 at 0, falling linearly to 0 at 0.25 s, and 0 after.
- Every value is finite and never negative.

**The lost coin, called a wreck in code.** A unit that is lost stays drawn until its stage's loss time ends (`UnitTrack.At` and `PlaybackPhase.LossEnd`). Don't change that timing: the pile's count and the order of stages follow the reference. The wreck starts **at** `LossEnd`, as a separate coin that copies the lost unit's look and plays for `WreckSeconds`:

- `PlaybackWreck.cs` in `AgentWars.Presentation/Playback`: a record of `BoardUnit Unit`, `HexCell Cell` and `double Progress`, from 0 to 1.
- `PlaybackMoment` gets `ImmutableArray<PlaybackWreck> Wrecks { get; init; } = [];`, like `SightMs`, so no constructor changes.
- `UnitTrack.WreckAt(double elapsed)`: when the track has a `Loss` and `LossEnd <= elapsed < LossEnd + WreckSeconds * 1000`, it returns a wreck. Its cell is where the track stood just before the loss (`Position(LossEnd - 1)`). If that position is mid-path, use the path's cell nearest `Along`. When it is null (a unit carried by another, which is hidden in the air stages), there is no wreck. Add a test case for it.
- `PlaybackScript` collects the wrecks into each moment. A finished moment (`IsFinished`) has none. Read how the script gives the same piles again while nothing changes (`architecture-v1.md`, the four rules), and give the same `Wrecks` array again while it is empty.
- `WreckMotion.cs`, static, from `Progress` (`WreckSeconds` = 0.7):
  - `FlashMix(p)`: the share of white mixed into the body, 0.7 at 0, falling to 0 at p = 0.17.
  - `Scale(p)`: 1 until 0.17, then easing in to 0.15 at 1.
  - `Sink(p)`: 0 until 0.17, then easing in to 1.6 world units at 1.
  - `Alpha(p)`: 1 until 0.64, then linear to 0 at 1.
  - `BurstStarts(previous, now)`: true when the burst's start (p = 0) lies in `(previous, now]`, or `previous` is null. The burst then fires once.

**Work in `AgentWars.Godot/Terrain`:**

- **Marks.** Move the building of the mark nodes out of `PlaybackLayer` (`BuildOutline` and `SetMarkVisible`) into a new class `CombatMarks`, so that `PlaybackLayer` stays under 600 lines.
  - Each mark gets a glow quad behind its sprite. It is 1.6 times the sprite's size, with a radial `GradientTexture2D` from white to clear, unshaded, additive blend, and no depth test, just under the sprite's priority. `MapDrawOrder.Playback` is 7 and `SightLines` is 6, so there is no free number between: add `MapDrawOrder.PlaybackGlow` = 7, move `Playback` to 8, and add the new constant to the list that `MapDrawOrderTests` checks for strictly rising values.
  - `CombatMarks` records the time each mark first showed (a clock it advances in `Show`, from the frame's delta) and sets the sprite's scale and the glow's alpha from `MarkMotion` each frame while marks show.
  - With `LookEffect.MarkMotion` off, the marks show at scale 1 with no glow, as today.
- **Wrecks.** A new class `WreckLayer`, owned by `MatchMap` beside `UnitLayer`:
  - A pool of `CoinStack` values, made with the same kit, with no stem, ring or badge shown. Add the constructor flag `CoinStack(UnitCoinKit kit, bool stem)` here (Phase 6 uses it too): without a stem, the stem and its foot are not made.
  - Each frame of a playback, `MatchMap.ShowMoment` gives it `moment.Wrecks`. Each wreck takes a stack. Its look is the unit's coin look (body, rim, symbol and direction, with the badge hidden), with the body mixed toward white by `FlashMix` through `UnitCoinKit.BodyOf`. Quantize the mix to steps of 0.1 so the cache stays small.
  - Set the scale, the height minus `Sink`, and the alpha. Quantize the alpha to steps of 0.1 for the same reason.
  - Place the wreck 0.5 world units toward the camera from its pile, so it lies in front of a pile that survives.
- **The burst.** A pool of 12 `CPUParticles3D` nodes made when the layer is made, each one-shot:
  - 18 particles, `Explosiveness = 1`, a lifetime of 0.55 s, a speed of 3 to 6, a spread of 70 degrees around up, and a gravity of (0, -6, 0).
  - Each particle is a billboard quad of 0.35 to 0.6, with a color ramp from `#FFE08A` through `#E0702A` to `#3A3A3A` at alpha 0.
  - `WreckMotion.BurstStarts` decides when to `Restart()` one at the coin's top. With more wrecks at once than emitters, the extras get no burst. Log the most at once that you saw.
  - With `LookEffect.LostCoins` off, there are no wrecks and no bursts.
- **Clearing.** `WreckLayer` hides everything when the playback ends and when the board changes viewer, as `PlaybackLayer.Clear` does.
- Add `MarkMotion` and `LostCoins` to `LookEffect`.

**Tests:**

- `MarkMotionTests`: the ends, the peak at 0.12 s, the flash ending at 0.25 s, the pulse's range.
- `WreckMotionTests`: the ends, each curve moving one way only, and the burst firing once over a sweep of uneven frame steps.
- `PlaybackScriptTests`, or the existing test class of the timeline: a turn with one melee loss has no wreck before `LossEnd`, a wreck at the loss's cell from `LossEnd` until 0.7 s later, none after, and none in a finished moment. Also an air unit lost over its strike target wrecks at the target.

Run `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~MarkMotion|FullyQualifiedName~WreckMotion|FullyQualifiedName~Playback|FullyQualifiedName~MapDrawOrder|FullyQualifiedName~MapLaunchOptions"` and `python tools/check_scene.py`.

**Checks:**

- The measurement runs below play observed turns, so they are also this phase's check for errors: read each run's output for `ERROR:`, `SHADER ERROR` and exceptions. Don't add a separate long play session, because the testing policy keeps those for the final stage.
- Add one `measure=` run of `recording=$S/samples/fog-off.agentwars`, which plays the replay through the same playback, and read its output the same way.
- If you can drive the running game, pause it in a casualty stage and take pictures. Otherwise put "the marks pop, flash and pulse, and a lost coin flashes, shrinks and sinks with a burst" on the Review List.

**Measure:** a `measure=` run of an observed match plays turns. Do three alternating runs with `effects-off=markmotion,lostcoins` on both maps, and compare the averages.

**Documents:**

- `doc/ux/map-overlays.md`: the Combat mark and Loss mark rows, and a Known Deviations entry for the motion.
- `doc/ux/resolution-playback.md`, Stages: a lost unit's coin flashes, shrinks and sinks after its stage's loss time, with a burst. It is a new entry under Known Deviations, the user's decision, and it doesn't change when a unit goes.
- `doc/architecture-v1.md`: the playback rules paragraph gets the wrecks.
- `AGENTS.md`: `markmotion` and `lostcoins` in the `effects-off` row.

**Commit:** "Animate the combat and loss marks and let lost coins flash, shrink and sink".

---

## Phase 6: The Map Proof's Coins and Battle View

**Why.** The user chose the same coin and symbol look for the proof's battle view, and nothing more. `TokenLayer` draws the proof's and the battle's sample coins with plain lit cylinders and no symbol.

**Work:**

- **`AgentWars.Presentation/Map/SampleBoard.cs`:** `SampleCoin` gets a `UnitType Type`. `SampleBoard` and `BattleBoard` set it deterministically from the coin's number: infantry, armor, air and missile in turn. Never use naval on land. Keep the coins' cells and counts unchanged.
- **`AgentWars.Godot/Terrain/TokenLayer.cs`:** build each sample coin from `CoinStack` and one `UnitCoinKit`:
  - The body in the side's color, a white rim, the type's symbol, not mirrored, and the count as the badge.
  - Two coins for a count of 2 or more, as in a match.
  - Use the constructor flag `CoinStack(UnitCoinKit kit, bool stem)` that Phase 5 added, or add it if Phase 5 isn't done. The sample coins keep no stem and `TokenPlacement.SampleHover`, as `architecture-v1.md` documents.
- **Turning and size.** `ProofLayer` passes the camera's turn to `CoinStack.Face`, and the badge and symbol band updates of Phases 1 and 3, from the place where the proof updates each frame (read `MapView`). Reuse `UnitLayer`'s helpers where you can. If the helpers can't be shared without moving code out of `UnitLayer`, move them into a small class used by both, and log it.
- **Nothing else changes** in the battle: no battle header, no entry markers, no selection in battle.

**Tests:** the boards are tested today in `Surface/PlacementTests` and `Map/CellLookTests`. Add `Map/SampleCoinTypeTests`: the types follow the rule for both boards, and the cells and counts are the same as before the change. Take the expected cells from the existing tests.

Run `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~SampleCoinType|FullyQualifiedName~PlacementTests|FullyQualifiedName~CellLookTests"` and `python tools/check_scene.py`.

**Pictures:** `battle` and `proof-close`, also with `turn=120`, into `$S/p6/`. The coins look like a match's coins, with raised symbols at the close view.

**Documents:**

- `doc/architecture-v1.md`, Tokens and stacks: the sample coins now use the match's coin.
- `doc/ux/map-surface.md`, Strategic and Tactical Differences: one sentence.

**Commit:** "Draw the map proof's and battle's sample coins with the match's coin and symbols".

---

## Phase 7: Dash Flow and Flight Arcs

**Why.** The user chose a slow flow on march and ferry lines, and arcs for air flights, strikes and missiles, as drafts and in playback. Ground routes stay on the relief.

**Which lines do what:**

| Line | Where it comes from | Flow | Arc |
|---|---|---|---|
| March, the solid and dashed parts | `OrderLines.March`, not a preview | Yes | No |
| March hover preview | `HoverRoutes.March` | No | No |
| Ferry draft | `OrderLines`, `drafts.Ferries` | Yes | Yes |
| Ferry hover preview (air units) | `HoverRoutes.Ferry` | No | Yes |
| Ranged attack | `AttackSolid` | No | No |
| Air strike, air drop | `AttackDashed` drafts | No | Yes |
| Missile launch | `AttackDotted` drafts | No | Yes |
| Reach outline | `RangePerimeter` | Unchanged (already moves) | No |
| Playback `Outbound`, `Return`, `Launch` | `PlaybackLine` | Unchanged | Yes |
| Playback `Shot` (ground fire and air return fire) | `PlaybackLine` | Unchanged | No |

"Unchanged" means as today: `PlaybackLayer.BuildLine` already moves every dashed or dotted playback line (`Outbound`, `Launch` and a dashed `Shot`) at `OrderLineLook.FlowSpeed`, and leaves solid ones still. Keep that, and don't stop it. The same goes for the reach outline. A ferry is an air unit's flight, so it arcs as well as flows. Its glide in the movement stage of playback stays on the ground, because playback draws no line for movement. The decisions log already holds both, so don't log them again.

**The flow.** On a dashed part, the dashes move toward the target at `OrderLineLook.FlowSpeed / 2` (1.5 units a second), through the shader's existing `speed`. A solid part shows nothing moving with dashes alone, so the shader gets a band:

- In `order_line.gdshader`, add `uniform float band_period = 0.0;`, `uniform float band_length = 1.2;` and `uniform float band_mix = 0.35;`.
- When `band_period > 0`, the color is mixed toward white by `band_mix` where `mod(UV.x - TIME * speed, band_period) < band_length`.
- Solid flowing lines use `band_period = 6` and the same speed. The casing doesn't take the band.

**The arc.** `FlightArc.cs` in `AgentWars.Presentation/Surface`, static. `ImmutableArray<RoutePart> Raise(ImmutableArray<RoutePart> parts, double worldWidth)`:

- `RouteLine.Cut` splits a line into a part at every terrain column's edge, not only at the seam, so most lines have several parts. Each part's X is moved by `WidthsFromHome * worldWidth` into its column's own range. Pass `ground.Surface.Frame.WorldWidth`.
- Let `s` run from 0 to 1 by the length in the XZ plane along all the parts together, in order. A part's last point and the next part's first point are the same place, so they add no length.
- `chord` is the straight XZ distance from the first point to the last, with each point's X put back by `+ WidthsFromHome * worldWidth`, so that a line across the seam gets its true length.
- `peak = clamp(0.22 * chord, 4, 24)`.
- Each point's height becomes `max(lerp(y0, y1, s) + peak * 4 s (1 - s), groundY(s))`. `y0` and `y1` are the first and last points' heights, and `groundY(s)` is the point's own height from `RouteLine`, which already includes `RouteLine.Lift`.
- The ends don't move.
- No resampling. `RouteLine` already cuts every leg into pieces of at most 1 world unit (`PieceLength`), so two neighboring hexes, 10 units apart, give at least 11 points, which draws a smooth curve for the smallest peak of 4.
- The ribbon's texture coordinate and `PlaybackLayer.LengthOf` both measure length in the XZ plane, so the dashes and a playback line's growth keep working on a raised line. The dashes look a little longer on the arc's steep ends, which is fine.
- `double HeightAt(double s, double chord)`, for the coins, returns `peak * 4 s (1 - s)`.

**Work:**

- **`OrderLineSpec`** gets `bool Flows` and `bool Arcs`, both false by default, set by `OrderLines` and `HoverRoutes` as the table says. Update `OrderLineSpec`'s comment.
- **`OrderLayer.Rebuild`:** when `Arcs` is set, build with `FlightArc.Raise(RouteLine.Build(...), ground.Surface.Frame.WorldWidth)`. When `Flows` is set, use the flow speed and, on solid parts, the band. Add `MaterialOf` parameters through a small record if the argument count would pass the limit.
- **`PlaybackLayer`:** `Outbound`, `Return` and `Launch` lines are raised the same way. A line grows by `reveal`, which reads the length along the mesh, so it still grows from its start.
- **Flying coins.** A coin that flies with its line follows the arc. That covers an air unit flying out and back (`UnitTrack.Flying` and its `Glide`), the missile's own coin (`MissileFlights`), and an air drop's carrier.
  - `PlaybackUnit` gets `bool Flies { get; init; }`, set where those glides are made: the two glides in `UnitTrack.Flying`, which serve both air units and the missiles of `MissileFlights`. `MoverGroups` groups movers into `MoverGroup` values, so it must carry `Flies` into the group, with a case in `MoverGroupsTests`.
  - `UnitLayer.PlaceMover` sets the stack's `Lift` (Phase 4) to `FlightArc.HeightAt(fraction, chord)` when the group flies, and to 0 otherwise. Don't set the root's height in `PlaceMover`: `Finish` calls `PutOnGround`, which writes every placed root's height from the ground again and adds `Lift`.
  - The stem then reaches the flying coin through Phase 4's lift overload of `TokenStem.Of`. Without it, the stem would stop at the coin's resting height and leave a gap.
  - Check that the chips' anchor follows, as in Phase 4.
- **The arrowhead** at the end of an arc: `RibbonMeshes.Arrow` already builds it flat, from the last segment's direction in the XZ plane at the end point's height, and the arc's end is on the ground, so it should need no change. Check it in the picture.
- Add `RouteFlow` to `LookEffect`. When it is off, the new flow of march and ferry lines doesn't move and has no band. It leaves the reach outline's and playback's existing motion alone, so that the measurement shows only the new cost. Arcs have no switch, because their cost is a few more ribbon vertices.

**Tests:**

- `FlightArcTests`:
  - The ends unchanged.
  - The highest point at the middle for a flat route, `peak` above the chord.
  - Never below the ground's points.
  - Continuous across two parts that split at a column's edge, and across the seam, where the second part's `WidthsFromHome` differs: the chord there is the unwrapped one.
  - The peak clamps at 4 and 24.
  - The number of points is unchanged.
- `Orders/OrderLinesTests` and `Orders/HoverRouteTests`: each row of the table gets the right `Flows` and `Arcs`.
- The playback tests: `Flies` is set on an air unit's outbound and return glide and on a missile's flight, and not on a march.

Run `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~FlightArc|FullyQualifiedName~OrderLines|FullyQualifiedName~HoverRoute|FullyQualifiedName~Playback|FullyQualifiedName~TokenStem|FullyQualifiedName~MapLaunchOptions"` and `python tools/check_scene.py`. Take one windowed picture after the shader change and read its output for shader errors.

**Pictures and checks:**

- A draft can't be made from the command line. Drive the running game to give a march, a ferry, an air strike and a missile launch from the home stack, and take `home-close`. If you can't, put it on the Review List.
- The measurement runs below play observed turns. Read their output for errors, as in Phase 5, and add one `measure=` run of `recording=$S/samples/fog-off.agentwars` for the replay. Don't add a separate play session.

**Measure:** three alternating runs with `effects-off=routeflow` on the global match, and compare the averages.

**Documents:**

- `doc/ux/map-overlays.md`: the table's March, Ferry, Air strike, Missile launch and Flights rows, and the sentence "Lines lie on the ground and follow the relief", which now holds only for ground routes. Add Known Deviations entries for the flow and the arcs, with Electron's flat, still lines as the contrast.
- `doc/ux/resolution-playback.md`, Stages: flights and missiles arc, and their coins follow.
- `doc/architecture-v1.md`: one sentence where routes are described.
- `AGENTS.md`: `routeflow` in the `effects-off` row.

**Commit:** "Let march and ferry lines flow and lift flights, strikes and missiles into arcs".

---

## Phase 8: The Two Slow Frames

**Why.** G7.1 left a first frame of about 100 to 130 ms at the closest view, from the first build of the units and detail layers, and a 99th percentile of 24 to 27 ms at a replay's wide view, from a turn's change (`doc/architecture-v1.md`, A recording that plays). The user chose to warm up behind the loading screen first, then to measure the replay, fix it only where that is safe, and otherwise record the numbers. This phase also covers the cost that the new symbol meshes and particles add to a first frame.

**Step 1: find where the time goes.** Add temporary timing, and don't commit it.

- Put a `Stopwatch` around each step of `MatchMap.Show` and of the first update of each layer at the closest view (`_details.Update`, `_infra.SetClose`, `UnitLayer.Show`, the first `SetRaised`). Print the times with `GD.Print`.
- Also print `Performance.GetMonitor` of the pipeline compilation counters that Godot 4.7 gives (look for `PipelineCompilations` in `Performance.Monitor`) before and after the first frame, so you can tell a shader compile from work in C#.
- Run `match=western_europe sides=2 seed=1 observe=on view=closest measure=...` and the global match three times each, and write down the steps over 5 ms.

**Step 2: the warm-up.** Find where the loading screen hides and the first view is drawn. `GameClient.FinishStart` hides `_loading` before the first view arrives, so check whether the map is already on screen then. Then:

- **Warm-up work** runs while the loading screen still covers the map: before `_loading.Visible = false`, or by keeping the loading screen until the first view is drawn. `MatchMap` has no `FirstViewShown` today, so the second way means adding one (an event or flag set in `MatchMap.Show` when `first` is true). Choose the one that doesn't change the screenshot's timing, and log it. Opening a recording has its own path through `_recordings`: check whether it shows the loading screen too, and warm up there only if it does.
- **`UnitLayer.WarmUp(IReadOnlyList<RgbColor> seatColors, int stacks)`:**
  - Fills the pool to `stacks` (the first board's pile count plus 16, or 64 when that is not yet known).
  - Makes every body, edge, stem, rim, symbol and relief material that the seats' colors need at alpha 1.
  - Builds the 12 relief meshes, then parents the stacks under their column, hidden.
- **Pipelines.** If Step 1 shows shader compiles in the first frame, show one stack of each material, the wreck's flash material and one particle emitter for a single frame, behind the loading screen, at the camera's target, then hide them. Check with the counters that the first frame no longer compiles.
- **`WreckLayer` and the bursts** make their pools in the same warm-up.
- **Don't spread the first build over several frames.** G7.1 found that it shows as missing coins.
- **The detail layers** (lines, names, close-view marks) build their geometry when the close view first shows, on a worker or in steps already. Warm up only their materials and shaders, not their geometry, unless Step 1 shows a single step of over 30 ms that can run behind the loading screen without lengthening the start by more than 0.5 s. Log what you chose with the numbers.
- Add `Warmup` to `LookEffect`. When it is off, nothing is warmed up, for on and off measurement.

**Step 3: the replay's turn change.**

- Measure `recording=$S/samples/fog-off.agentwars measure=...` three times with `effects-off=warmup` and three times without, alternating.
- Use the timing from Step 1 on the steps of a turn change: the new board's `Show`, `ApplyLooks`, `ShowBlocks` and `SetExplored`.
- A fix is **safe** when it leaves every coin, mark, border and line of the new board drawn on the frame where the new board shows, and has a unit test. For example:
  - Skip a step whose input didn't change (`MapBoard.LooksLike` shows the pattern).
  - Reuse a pool node instead of making one.
  - Move work that draws nothing new to the next frame, such as an explored-state update for the detail layers when no hex changed.
- Don't defer coins, marks or borders, and don't change the playback's order.
- Stop after two safe fixes or when the wide view's median 99th percentile is under 16.7 ms, whichever comes first. Record the numbers before and after.

**Tests:** a unit test for each new presentation helper, such as the pool size rule or a "nothing changed" check. Run them, plus `python tools/check_scene.py`.

**Measure:**

- The first frame: the `worst_ms` of the closest view, three alternating runs with `effects-off=warmup` and without, on both maps.
- The start time from launch to the first picture, which must not grow by more than 0.5 s.

**Documents:**

- `doc/architecture-v1.md`, A recording that plays: the new numbers, and what was fixed and what was left, replacing the sentence that the first frame "is left as it is".
- `doc/devleopment-plan-godot-v2.md`: the G4.5 line "To G7.1 and G7.2: the slow frames where a turn changes" says what is done. Read **Shared Files** first.
- `AGENTS.md`: `warmup` in the `effects-off` row.

**Commit:** "Warm up the coins behind the loading screen and trim the replay's turn change" (adjust it to what was done).

---

## Phase 9: Everything Measured, Pictures for the Review, and the Documents

**Work:**

- **Frame times.** Three alternating runs on both maps of everything on, and of `effects-off=rims,symbols,markmotion,lostcoins,routeflow,warmup`. Add a "The G7.2 look" paragraph and table to `doc/architecture-v1.md`, Measured Frame Times, in the form of "The G7.1 look": the median 99th percentile and the average in brackets.
- **Pictures.** Take every standard picture into `$S/final/`, and compare each with `$B`, or with the fallback that Taking a Picture describes. In your report, say what changed in each.
- **Documents.**
  - `doc/devleopment-plan-godot-v2.md`: the G7.2 row gets "**Built** on <date>", a short list of what is built, and "The user's one review round for G7.2 follows", as the G7.1 row has. Read **Shared Files** first.
  - `AGENTS.md`, The Project, and `README.md`'s client paragraph: the sentence about the map's look gains a few words about raised symbols, animated marks and arcing flights.
  - Search `doc/` for `TokenLayer`, `SampleHover`, `flat and clean`, `Torus`, `x_destroyed`, `PixelSize = 0.0226` and the old badge wording, and fix anything that is now wrong.
- **The Review List.** Add it to your report, not to a file. It lists what the user should try because an agent can't:
  - the hover outline and the pulse in a live match
  - the stack lift on selection
  - the marks' motion and a lost coin in a played turn
  - drafts of each line kind with their flow and arcs
  - flying coins in playback
  - how the symbols read at the middle view on the user's own screen
  - any check that a phase couldn't do

Run `python tools/check_scene.py` and the targeted tests of the phases whose code you touched in this phase.

**Commit:** "Record the frame times and documents of the final coins and feedback".

## Done When

- Coins have a rounded, lit rim and a badge of 13 to 20 px, and the face's color is unchanged.
- Symbols are raised meshes made from the reference's SVGs at the nearer views and flat pictures at the far ones, and they read at every view.
- The ring pulses, selected stacks lift, and the player's own coin under the pointer has an outline.
- Combat and loss marks pop, flash and pulse, and lost coins flash, shrink and sink with a burst.
- The map proof's and battle's coins match the match's coins.
- March and ferry lines flow, and flights, strikes and missiles arc, as drafts and in playback.
- The first frame and the replay's turn change are measured. Each was fixed or recorded.
- Every effect that costs frame time has an `effects-off` name and was measured in the same build.
- The documents describe the result, with each deviation from Electron listed as the user's decision.
