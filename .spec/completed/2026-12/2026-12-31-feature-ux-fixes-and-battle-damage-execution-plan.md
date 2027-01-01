# Execution Plan: Popup Fixes, Damage to Sub-Units and Map Effects

This plan builds seven pieces of work on the branch `feature/ux-fixes-and-battle-damage`:

1. **Popup size.** The commanders' message window and the loss popup open at their final size. Today both open much too tall and shrink a frame later.
2. **Loss popups for everyone.** Every battle beat and every world-map turn with losses shows the loss popup to anyone fighting, watching or observing, and files it in Reports. It lists destroyed and damaged units under their side. An observer who steps back through world turns in Playback sees each turn's popup too.
3. **Step losses for sub-units.** With the match's Step losses option on, a sub-unit takes as many hits as its parent's type: infantry and air 2, armor and naval 3, missile 1.
4. **The handle error.** No resource that the client makes in code is collected while Godot takes it, which is the known cause of "Handle is not initialized" in the Reports tab.
5. **Godot 4.8.** The client moves from Godot 4.7.2 to 4.8.
6. **Time and token numbers.** The README's metrics and charts run through this feature, with the Godot upgrade as a stage of its own. The pull request stage makes the numbers, and a small tool change comes first.
7. **Map effects.** Glowing territory borders, dimming of explored hexes out of sight, front lines, light that follows the season, and a miniature-look blur when the map is tilted. All are on by default, and each has its own switch and its own commit.

**Phases 1 to 12 are done and committed. The work that is left starts at phase 13.** Phases 1 to 12 stay here as the record of what was built.

"Loss popup" means the toast at the bottom right of the map (`AgentWars.Godot/Chrome/MapToast.cs`). "Message window" means the band with the commanders' words (`AgentWars.Godot/Chrome/MessageWindow.cs`).

The owner's answers are the `User` rows of `.spec/2026-12-31-feature-ux-fixes-and-battle-damage-decisions.md`. Read them first. They win over this plan, and a later `User` row wins over an earlier one on the same point.

**The promise that every phase keeps:** with Step losses off, a battle resolves to the same state, with the same random draws in the same order, as before this work. The parity tests run with the option off and check this. Never change an exported or recorded value to make one pass.

## How To Work Through This Plan

Work one phase at a time, in order.

- Before you start, run `git branch --show-current`. Stop and report if it is not `feature/ux-fixes-and-battle-damage`.
- Each phase ends in a state that builds with no warnings, passes its targeted tests, and has its documents updated.
- **Commit at the end of each phase, when your run has permission to commit.** Do not push. If your run has no such permission, leave the work uncommitted and say so.
  - The message describes the work. It never names a phase, a step, a run or any other label from this plan (rule 12). The same holds for code, comments, `doc/` and the decisions log. The milestone labels in `doc/data/effort-categories.csv` are chart labels of the repository and may stay.
  - Stage the decisions log with every commit. Do not stage this plan. The pull request stage archives both under `.spec/completed/2026-12/`.
  - The message ends with a `Decisions:` section, one bullet for each row added since the last commit, as `- [<Source>] <Decision> (<Reason>)`, or `Decisions: none new.` The trailer `Co-Authored-By: Claude <model> <noreply@anthropic.com>` comes last and names the model that commits.
- **Log each judgment call** as a new row in the decisions log, with the stage as your run names it and the source `Agent (<model>)`. Use one sentence for the decision and one for the reason, and write `|` as `\|`. Never edit an earlier row or add a `User` row.
- Line numbers and signatures in phases 1 to 12 were read at commit `cbdcacbd`, and those in phases 13 to 18 at `080d40ae`. If the code differs, trust the code for what exists and this plan for the result. If you cannot reconcile them, stop and ask.
- **To stop and ask**, leave the phase uncommitted and reply under a `QUESTIONS` heading: numbered, each with a short title, context and two to four options, your recommendation first.
- Do not widen a phase. Report problems you notice elsewhere.

| Phase | What It Delivers | Needs | State |
|---|---|---|---|
| 1 | Godot 4.8, installed beside 4.7.2 and named everywhere | None | Done: `917d47c1` |
| 2 | Every resource made in code is held until Godot has it, with a check that keeps it so | None, but it follows 1 so that it is built on 4.8 | Done: `52e6d6a1`, `6ba35a12` |
| 3 | Both popups open at their final size | None | Done: `b9471ffa` |
| 4 | The world-map loss popup lists damaged units under their side, also for an observer in turn Playback. Raises the protocol to 6 | None | Done: `66ba3cdd` |
| 5 | The beat loss popup for observers and watchers | None | Done: `dc9074c6` |
| 6 | Sub-units carry lost steps through state, files and views | 4, which raises the protocol | Done: `8b60f256` |
| 7 | Hits wear sub-units down, and the beat records the damage | 6 | Done: `2df7b739` |
| 8 | Damaged units bring all sub-units, and the battle's end counts hits | 7 | Done: `55d8937c` |
| 9 | The beat loss popup lists damaged sub-units | 4, 5, 7 | Done: `5893fe12` |
| 10 | Cracks, damage marks and strength text on sub-units | 6 | Done: `587e495e` |
| 11 | AI commanders see strengths and correct odds, and a last document check | 8 | Done: `b858462e` |
| 12 | The effort tool counts a branch that is not merged yet, and its charts have room for the new stage and a fifth model | None | Done: `080d40ae` |
| 13 | Room in the shared files, in a commit of its own, then glowing territory borders | None | Open |
| 14 | Dimming of explored hexes out of sight | None | Open |
| 15 | Front lines on the world map and in battles | None | Open |
| 16 | Light that follows the season | None | Open |
| 17 | The miniature-look blur at a tilted view | None | Open |
| 18 | All five together: frame times, the proof that each can be reverted, and a last document check | 13 to 17 | Open |

### Checks in Every Phase

Run targeted checks only. Paths are from the repository root.

1. `dotnet build AgentWars.slnx`: no warnings, no errors. Confirm that it succeeded before you trust a test run.
2. The test classes that the phase names, for example `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~BattleMeleeTests|FullyQualifiedName~BattleEndTests"`.
3. `dotnet test AgentWars.Guardrails.Tests`.

Compare a failure with `doc/known-test-failures.md` before you look for its cause. Do not run a baseline, a whole suite, the `TwoProcess` tests, the Godot load check or the client in these phases. Phase 1 is an exception and lists its own checks. Phases 13 to 18 start the client for pictures and measurements, because they draw things that no unit test sees: see **Checks for Phases 13 to 18**. They leave the load check to the full tests. See **Left for the Later Stages**.

### Rules That Are Easy to Break Here

- **File size.** 600 lines is the target. `BattleHost.cs` has 599, `MatchChrome.cs` 597, `PlayedMatch.cs` 595 and `AirRangedRun.cs` 588. Put new code in the new types this plan names.
- **Arguments.** At most 6 for each method, constructor or positional record.
- **Comments.** Every new or changed member needs the `<summary>` and `<remarks>` layout of rule 04. When you change what a member does, correct its comment too.
- **No rules in Godot.** Logic that needs a test goes in `AgentWars.Presentation` or `AgentWars.Core`.
- **Text** uses `CultureInfo.InvariantCulture`, `StringComparison.Ordinal` and `\n`.
- **Tests that last.** No fixed waits, short time limits, fixed ports or dependence on order. Wait on a condition, with a hang limit of minutes. Write files only to a temporary folder that the test removes.
- **Resources made in code** go to Godot through `HeldCalls` once phase 2 is in, or stay in a variable with `GC.KeepAlive` after the call. This holds for the new code of phases 3 to 10 too.
- **Godot commands** use 4.8 through `$env:GODOT_PATH` of your own shell. See phase 1. Never change the user variable.
- **Scratch files** go in your run's scratch folder, never in the repository.

## Phase 1: Upgrade Godot to 4.8

### Verdict: No Significant Risk

The user wants the upgrade unless there is significant risk. The evidence below shows none. The open points are small or can be checked in later stages, and the commit can be reverted by itself.

Godot 4.8 is a stable release (`4.8-stable`, December 10, 2026) with a .NET build, export templates and `SHA512-SUMS.txt`. `Godot.NET.Sdk` 4.8.0 is on nuget.org. The official migration guide says that for most games made with 4.7 "it should be relatively safe to migrate to 4.8".

A scratch copy of this repository at `cbdcacbd`, with only the SDK line changed, was tried on the development machine (Windows, Forward+, GeForce GTX 1060):

| Check | Result on 4.8 |
|---|---|
| `dotnet build AgentWars.Godot` with SDK 10.0.1xx | No warnings, no errors |
| Headless `--import` | Exit code 0, no error or warning lines |
| `tools/check_scene.py` | Passed |
| Closest map view with heat, and with rain | Same picture as 4.7.2 by eye for heat. The mean difference is under 1 of 255 for heat and under 4 for rain, whose effects move |
| New-game screen | Mean difference 0.03 of 255 |
| `measure=` on Western Europe | Average frame times within 0.2 ms of 4.7.2 in all four views. Start took 8.4 s against 7.7 s, and memory rose by about 60 MB, from one run each |
| The first frame of a panel with wrapped text, with the fix of phase 3 | Same sizes as 4.7.2 |
| The disposable toy, `learning/HexToy` | Fails to restore on `net8.0`, builds on `net10.0` |

**One thing was not explained.** The first of eight 4.8 picture runs did not exit within 100 seconds, although it had saved its picture and logged "The program ends". The next runs, four of them with an empty profile, all exited in 11 to 13 seconds. One slow exit in eight, with nothing lost, is not a significant risk. The try-out stage watches for it.

Exports with the 4.8 templates, a played match, Linux and macOS were not tried. Later stages check the exports and a match on Windows.

### What the Migration Guide Lists, Against This Client

| Change in 4.8 | Here | Check |
|---|---|---|
| .NET 10 is the lowest target | The client already targets `net10.0`. The toy targets `net8.0` and must move | Build both |
| `Alt+Enter` toggles full screen by default | The client has its own window mode setting, and Enter in the chat field sends a message. Switch the shortcut off, so nothing changes for the player | Try-out |
| The depth buffer is resolved after the transparent pass only on request | `cloud_deck.gdshader` and `heat_shimmer.gdshader` read depth. The pictures match, with MSAA off | Pictures again in the try-out, with MSAA on too if a setting offers it |
| `Image.generate_mipmaps` and `compress` got optional parameters | Four calls of `GenerateMipmaps`. Source compatible | Build |
| Import files got new keys | Each texture's `.import` file gains three lines on the first import | Commit them with this phase |
| Removed or changed: `DisplayServer.orientation_changed`, `Node3D._enter_world`, blend space triangles, `ScriptEditor`, GDScript document types | Not used | Build |
| New defaults for new projects | They do not apply to an existing project | None |

Open 4.8 regressions in Godot's tracker that could touch this client:

| Issue | Meaning Here |
|---|---|
| 126714: a container with a wrapped label cannot be moved in some cases | The popups are such panels. A test of their layout gave the same place and size as 4.7.2. The try-out looks at popups and tips |
| 126403: a button pressed while disabled still acts when it is enabled before the release | Small. The try-out holds a press on a disabled button |
| 126290: a disabled check box no longer raises `Toggled` when code changes it | No code here depends on it. The game sets disabled boxes with `SetPressedNoSignal` or before it connects them |
| 126012: heavy mouse and key input freezes some Windows exports | Seen with Proton, not reproduced on Windows by others. The try-out moves the mouse and types in the exported program |
| 126488: slower soft shadows | Not visible in the measurements above |
| 126658: loading C# scripts on several threads can corrupt a class name cache | The client's worker tasks load data and never scenes or scripts, and it does not call `LoadThreadedRequest` |

### Install Godot 4.8 on This Machine

Do this only on the development machine, and only when 4.8 is not there yet. Follow **Godot Setup** in `AGENTS.md`, with official release files only. **Remove, move or overwrite nothing of 4.7.2.**

1. Download `Godot_v4.8-stable_mono_win64.zip`, `Godot_v4.8-stable_mono_export_templates.tpz` (about 1.2 GB) and `SHA512-SUMS.txt` from the `4.8-stable` release of `godotengine/godot` into your scratch folder.
2. Compare both SHA-512 sums with the sums file **and** with the values under **Work** below. Stop if any differs.
3. Unpack the program into a new folder named `4.8`, beside the folder `4.7.2` that the present user variable `GODOT_PATH` points into. Keep the zip's own top folder, as the present install does.
4. Move the contents of the `templates` folder of the `.tpz` to `%APPDATA%\Godot\export_templates\4.8.stable.mono`, and check that `version.txt` reads `4.8.stable.mono`.
5. Set the path **for your own commands only**, and check it. The version must start with `4.8.stable.mono`:

   ```powershell
   $env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User').Replace('4.7.2', '4.8')
   & $env:GODOT_PATH --version
   ```

**No run changes the user variable `GODOT_PATH`.** Other sessions and `main` need 4.7.2 until this branch is merged. So every later run starts its Godot commands with the `$env:` line above. The two Godot MCP servers read the user variable, so do not use them on this branch.

### Work

1. `Godot.NET.Sdk/4.8.0` in `AgentWars.Godot/AgentWars.Godot.csproj` and `learning/HexToy/HexToy.Client/HexToy.Client.csproj`.
2. `net10.0` in `learning/HexToy/Directory.Build.props` and `HexToy.Client.csproj`.
3. `config/features` says `"4.8"` in both `project.godot` files. In the client's, add `window/size/enable_toggle_fullscreen_shortcut=false` under `[display]`, with a comment that says why.
4. `tools/godot_download.py`: `GODOT_VERSION = "4.8-stable"`, `TEMPLATE_VERSION = "4.8.stable.mono"`, the comments, and the pinned sums, which were read from the release's sums file:
   - Editor: `949d5e8cb5c6e59d6c62ba925e41eb944500a11f5bf3f1959bfc6adf7b416b61229814de9a9ab6f834f40db6324c7a7dd76c16bdd631a7829d1e128c234fca79`
   - Templates: `50110c0834c8a5bd183aba85842d6836798084f22f25874d8289f2a4605e2192b732aba35d9298deb46314765f36f8461526fa655f0660fc58495535b130992c`
5. Replace `licenses/godot-4.7.2/` with `licenses/godot-4.8.0/`, which holds `COPYRIGHT.txt` and `LICENSE.txt` from the tag `4.8-stable`, unchanged. The folder needs the full `4.8.0`, because `VendoredNoticesTests` compares its name with the SDK version in the project file. `COPYRIGHT.txt` differs from 4.7.2's and `LICENSE.txt` does not. Keep only one `godot-` folder.
6. `THIRD-PARTY-NOTICES.md` (the package is `GodotSharp` 4.8.0) and `licenses/README.md`: the new version and tag.
7. The tests and comments that name 4.7.2: `LogHeader.cs`, `LogHeaderTests.cs`, `ShippedPackages.cs`, `tools/export_client.py`, `tools/release_package.py`, `test_export_client.py`, `test_godot_download.py`, `test_release_package.py`. In `test_godot_download.py`, the case that refuses other templates must still use a version other than 4.8.
8. Build, run `--import` with 4.8, and keep the changed `.import` files. Look at `git diff` of every `.import` and `project.godot` file: only the new keys may appear.
9. Search for `4\.7` in the whole repository, outside `reference/`, `data/`, `.spec/`, `dist/`, `bin/`, `obj/` and `.godot/`. What remains must be history or have nothing to do with Godot, such as section 4.7 of the combat rules.

Use no API that only 4.8 has, here or in a later phase. Then this phase's commit can be reverted by itself.

### Checks

This phase needs more than the usual checks, because a build does not prove that the engine loads the client. Use a scratch `APPDATA` and `LOCALAPPDATA` for every start of the client.

1. The build of `AgentWars.slnx` and of `learning/HexToy/HexToy.slnx`.
2. `dotnet test AgentWars.Guardrails.Tests`, `AgentWars.Presentation.Tests` with `FullyQualifiedName~LogHeaderTests`, and `learning/HexToy/HexToy.Logic.Tests`.
3. `python -m unittest tools.tests.test_godot_download tools.tests.test_export_client tools.tests.test_export_platforms tools.tests.test_release_package tools.tests.test_release_archive`.
4. `& $env:GODOT_PATH --headless --path AgentWars.Godot --import`, then `python tools/check_scene.py`, and the same two for the toy.
5. The CI workflow `release.yml` installs Godot through `tools.godot_download`, so it needs no edit. Confirm that by reading it.

If a check shows a real break that is not a small, clear fix, stop and report. Then the work stays on 4.7.2, which is the newest 4.7 patch, and the other phases do not depend on 4.8. The user tied the README's upgrade stage to the upgrade, so ask about it in that report.

### Going Back

- **In the repository:** revert this phase's commit, build, and run `--import` with 4.7.2. If the import cache causes errors, delete `AgentWars.Godot/.godot`, which is not in version control, and import again. The same applies when someone switches between this branch and `main` in one folder.
- **On the machine:** nothing to undo, because 4.7.2 stays installed and the user variable was never changed.

### After the Merge: the Coordinator Switches the User Variable

No phase does this. After the pull request is merged, the coordinating session runs:

```powershell
$old = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
$new = $old.Replace('4.7.2', '4.8')
if (-not (Test-Path $new)) { throw "Godot 4.8 is not at $new" }
& $new --version
[Environment]::SetEnvironmentVariable('GODOT_PATH', $new, 'User')
```

To go back, run the same lines with `.Replace('4.8', '4.7.2')`. The full path is left out here because machine paths are never committed. The run that installs 4.8 reports it. Shells, editors and MCP servers that are already open keep the old value until they are started again.

### Documents

`AGENTS.md` (**The Project** and **Godot Setup**), `README.md` (lines 8 and 333), `.cursor/rules/17-godot-csharp.mdc`, `doc/architecture-v1.md` (32 and 910), `doc/game-vision-v3.md:85`, `doc/licensing-and-data-v1.md:59`, `doc/release-checklist.md:80`, `doc/ux/settings.md:56`, `learning/HexToy/README.md` and `doc/devleopment-plan-godot-v2.md` (222, 259 to 268). In the development plan, keep what was true on December 11 and add that the project moved to 4.8 on the day of this change.

## Phase 2: Hold Resources Until Godot Has Them

### What Is Known

During a match the client logged `System.InvalidOperationException: Handle is not initialized` twice: once inside a native call from `ReportsTab.Show`, and about two seconds later with none of our code on the stack.

**The cause is known, and Godot 4.8 does not fix it.** The pattern is a new resource that is made inside the call that hands it to Godot:

```csharp
frame.AddThemeStyleboxOverride("panel", new StyleBoxFlat { ... });
```

1. The C# binding passes only the native pointer. After it has read the pointer, nothing in C# holds the object.
2. If a garbage collection runs before Godot has taken its own reference, the C# object is collected and its handle is empty. Godot cannot make the handle strong again, and does not notice.
3. The next time the resource goes from one owner to two, Godot swaps the handle and logs the first error. For a style box this happens when `AddChild` puts the panel in the tree.
4. When the panel is freed later, Godot clears the handle and logs the second error.

A scratch project forced step 2 on 4.7.2 and on 4.8. Both gave the same two errors, and neither gave one when the object was held until the call returned.

- The log does not name the object. The entry's style boxes are the best candidate, because the first error came from the call that adds the entry to the tree. The work below covers them and every other resource that the client makes in code.
- `KeptResources` works around the same bug (godotengine/godot#112067) for loaded files. In 4.8 only the object that a method is called *on* is kept alive (#124714). The change that would keep the arguments alive (#124820) was still open on December 31, 2026.

**Do not investigate further, and do not try to make the error appear.** It did not appear by chance in 73,482 collections, so its absence in a run proves nothing.

### Work

1. Add `AgentWars.Godot/HeldCalls.cs`, a static class of extension methods. Each makes one engine call and then runs `GC.KeepAlive` on the resource. Explain the mechanism once, in the class comment, with the issue numbers. Give each only the parameters that callers use, and keep the engine's order and types (`StringName` for names):

   | Method | Engine Call |
   |---|---|
   | `OverrideStylebox`, `OverrideIcon`, `OverrideFont` on `Control` | `AddThemeStyleboxOverride`, `AddThemeIconOverride`, `AddThemeFontOverride` |
   | `PutStylebox`, `PutIcon` on `Theme` | `SetStylebox`, `SetIcon` |
   | `PutImage(image, width, height)` on `RichTextLabel` | `AddImage`. The four callers that pass `null, InlineAlignment.Center` pass the engine's defaults, so they need no extra parameters |
   | `DrawBox` on `CanvasItem` | `DrawStyleBox` |
   | `PutTexture` on `ShaderMaterial` | `SetShaderParameter` with a texture |
   | `TextureOf(Image)`, a plain static method | `ImageTexture.CreateFromImage` |

2. Replace every raw call in `AgentWars.Godot` of these methods. Counts at `cbdcacbd`: `AddThemeStyleboxOverride` 133 in 64 files, `AddThemeIconOverride` 3, `Theme.SetStylebox` 10, `Theme.SetIcon` 6, `RichTextLabel.AddImage` 9, `DrawStyleBox` 6, `ImageTexture.CreateFromImage` 19. Change nothing else in those lines.
   - An extension method needs a receiver, so a call without one, inside a control's own class, becomes `this.OverrideStylebox(...)`. The same goes for `AddImage` and `DrawStyleBox`.
   - `InspectionLayer.SetIcon` is that class's own method. Leave it alone.
   - Helpers such as `ChromeTheme.SetBoxes` need only their inner call changed.
3. `AddThemeFontOverride`: nearly every call passes a font that a static field keeps, so leave those. Use `OverrideFont` in `SplashScreen.cs:97`, which makes a new font, and in `PopupTabBar.cs:90`, which may pass `ThemeDB.FallbackFont`.
4. Use `PutTexture` for each shader parameter that takes a texture made in place: `TerrainView.cs:351,352,353,355,375`, its `ripple_noise`, which `RippleNoise()` returns, and `GroundMaterialLook.cs:36`. Leave a texture that a field keeps, such as those of `CellLookLayer`.
5. **Properties have the same flaw**, as in `Mesh = new QuadMesh { ... }`. Put the new resource in a local variable, set the property, and add `GC.KeepAlive(resource);` after it. In an object initializer, make the resource before the object, and call `GC.KeepAlive` after the whole statement. A `Lazy` factory gets a block body for this.
   - New in place: `OriginFlag.cs:54`, `StartCurtain.cs:332`, and in `Terrain/`: `CityLightLayer.cs:165`, `CombatMarks.cs:35,257`, `HeatShimmer.cs:33`, `SightLayer.cs:245`, `SmokeLayer.cs:131`, `UnitPieceKit.cs:99`, `WreckLayer.cs:292`.
   - Returned by a method and set at once: `SplashLogo.cs:65,81`, `TokenDocShots.cs:162`, and in `Terrain/`: `GroundLineLayer.cs:360`, `SightLayer.cs:231`, `TerrainView.cs:402`, `WallLayer.cs:124`. `ChromeTheme.Build` makes a new theme at each call, so `ProblemNotice.cs:40`, `TooltipLayer.cs:72` and `GameClient.cs:163` need it too.
   - A local that is last used in the property or call that hands it over: the `MultiMesh` of `CityLightLayer`, `HintLayer.cs:309`, `SightLayer`, `SmokeLayer` and `WeatherParticles.cs:102`, the `ramp` and `mesh` of `WreckLayer`, the `environment` of `MapLighting`, the materials of `CombatMarks.cs:242`, `HeatShimmer` and `SplashLogo.cs:79`, `WeatherParticles.cs:125`, `BuildPanelKit.cs:139`, the image in `ProductionSignFont.cs:86` and the `ButtonGroup` of `BattleListDialog.cs:154`.
   - Leave a resource alone when a field, a dictionary or a `Lazy` keeps it. `InfraLayer.cs:480,529` and `GroundLineLayer.MaterialOf` are such cases. `InfraLayer.cs` has 595 lines, so it should not grow.
6. The five new input events (`DocShotParts.cs:83,99,100`, `EconomyDocShots.cs:144`, `MapMeasurement.cs:374`) are resources too. Give each a local and a `GC.KeepAlive`.
7. Search once more for resources that a local or a method hands to an engine call or a property, and fix what is left. Nodes need nothing: only reference-counted objects have this flaw.
8. Do not change how `ReportsTab.Show` builds its entries, and do not patch the engine.

**Why this is safe across so many files.** Each wrapper makes the same engine call with the same values, so nothing on the screen changes. `GC.KeepAlive` does no work at run time and accepts null. It holds the object only until the call returns, so nothing lives longer than before. Two things need care: keep the order in which an initializer sets its properties, and keep each state's own style box where a loop makes one for each state.

### Tests

Add `AgentWars.Guardrails.Tests/Godot/GodotResourceLifetimeTests.cs`, in the style of `GodotCollectionLifetimeTests`. It reads each line of each file of `AgentWars.Godot`, skips `HeldCalls.cs` and lines that start with `//`, and fails on these patterns. A trial of all three on the code at `cbdcacbd`, with `ImageTexture.CreateFromImage` in place of `TextureOf`, found every call counted above and the places listed as new in place, with no false alarm:

| Pattern | Regular Expression |
|---|---|
| A raw call that has a wrapper | `\b(?:AddThemeStyleboxOverride\|AddThemeIconOverride\|DrawStyleBox\|AddImage)\s*\(\|\.(?:SetStylebox\|SetIcon)\s*\(\|\bImageTexture\.CreateFromImage\s*\(` |
| A property set to a resource made in place | `(?:^\s*\|[{,(]\s*\|\.)(?:Mesh\|Multimesh\|Material\|MaterialOverride\|MaterialOverlay\|Texture\|Environment\|Gradient\|ColorRamp\|Atlas\|Font\|BaseFont\|Theme\|Shader\|ButtonGroup)\s*=\s*(?:new\b\|HeldCalls\.TextureOf\()` |
| Another engine call that takes a resource made in place | `\b(?:SetShaderParameter\|AddThemeFontOverride\|SetTextureImage\|PushInput\|ParseInputEvent)\s*\(.*(?:\bnew\s+(?:\w*Texture(?:2D)?\|Font\w+\|Image\|InputEvent\w+)\b\|TextureOf\()` |

The `\|` in this table stands for a plain `|`.

- `SetIcon` and `SetStylebox` count only after a dot, so that `InspectionLayer`'s own `SetIcon` is not found.
- A field declaration such as `private static readonly CylinderMesh DiskMesh = new()` is not found, because a type name stands before the property's name. The field keeps the object.
- The second test shows that each pattern is found, also inside an initializer and with `= new()`. It shows that none of these is found: a wrapper call, a kept local, a field declaration, a comment, `SetIcon` without a receiver, and `SetShaderParameter` with a color or a vector.
- The test cannot see a resource that a method returns, such as `Mesh = MeshOf(part)`, or a local without `GC.KeepAlive`. Say so in its comment.

Run it, then break one call on purpose to see it fail, and put the call back. The load check, the pictures and the play in the later stages show that the client still looks the same.

### Documents

- `.cursor/rules/17-godot-csharp.mdc`: one rule beside the one about collections, which names `HeldCalls`, `GC.KeepAlive` for properties, and the test.
- The class comment of `KeptResources`: point to `HeldCalls` for resources that are made in code.
- `doc/` names neither `112067` nor `KeptResources` today, so nothing there needs a correction.

## Phase 3: Popups Open at Their Final Size

### Cause

A new `ReportBody` is a `RichTextLabel` that fits its content. Its minimum height comes from its *current* width. On the first frame its container has not sized it yet, so each word wraps onto its own line, and `Place` measures thousands of pixels. A frame later the width is right and the panel shrinks.

This was reproduced in Godot 4.7.2, and again in 4.8, with the same node structure: 2,035 px on the first frame, then 369 px. Setting `CustomMinimumSize` alone does not help, and neither does sorting the containers alone, because the containers keep a cached minimum size. The steps below gave 369 px on the first frame.

### Work

1. Add `AgentWars.Godot/Chrome/PanelMeasure.cs`, a static class with one public method, `Settle(Control panel, float width)`:
   1. Set `panel.Size` to `(width, 5000)`. The height is a named constant. A tall panel has no scroll bar while it is measured.
   2. Twice: walk the panel's tree from the top and send `Container.NotificationSortChildren` to every `Container`, then walk it again from the top and call `UpdateMinimumSize()` on every `Control`. Both walks are private recursive helpers. Two passes cover text nested in rows.
   3. The caller sets the final size in the same frame, so nothing is drawn at 5,000 px.
2. `MessageWindow`: `Show` sets a private flag that says the content changed. `Place` sets the body's width as now, then calls `PanelMeasure.Settle(this, width)` when the flag is set or the width differs from the last measured one, clears the flag, and goes on as now. `MatchMessages.Process` already calls `Show` and `Place` in the same frame.
3. `MapToast`: do the same, and also close a second gap. `ShowReport` can run after `MatchChrome._Process` has placed the toast for that frame, so the toast could be drawn once at its old size.
   - `Place(rightEdge, area)` stores its arguments, then arranges the toast if it is visible.
   - `Show` and `ShowReport` arrange the toast at once with the stored arguments, when there are any.
   - `MatchChrome._Process` calls `ReportToast.Place` only while the toast is visible today (`MatchChrome.cs:237`). Remove that condition, so it calls on every frame and the arguments are current before the first toast. Hidden, `Place` only stores them. Without this, the first toast of a match still has no arguments to arrange itself with.
4. Do not measure on every frame. The per-frame path keeps today's cost.

### Tests and Checks

This is engine layout, so it has no unit test. The build and guardrails must pass. The try-out stage checks it on screen.

### Documents

- `doc/ux/notifications-and-feedback.md`: state for both the toast and the message window that the panel opens at the size of its text and never shrinks after it appears.

## Phase 4: Damaged Units by Side on the World Map

### Today

`UpdateLines.Strength` puts damage in the "Updates" section. A player sees only the player's own damaged units, although the report already holds the enemy damage that the seat could see (`CombatReport.EnemyDamage`). An observer sees all sides mixed in one line.

### Result

Each side's loss section gets a line after its cause lines:

- `Damaged: 2nd Armor, 5th Infantry`, for units hit in combat.
- `Worn by weather: 7th Infantry`, for units that lost a step to the weather.

A side with damage and no destroyed unit still gets its section ("Your Losses", "Rome Losses", "Neutral Losses"). Repairs are not losses, so the "repaired" line stays in "Updates".

### Work

1. `LossLines`: move the part of `CauseLines` that writes one line into a public `UnitLine(string label, IReadOnlyList<LostUnit> units)`. It lists up to 3 units of a type by name with a flag, and groups more as `5x Infantry`. `CauseLines` calls it. Its output must not change.
2. Add `AgentWars.Presentation/Reports/DamageLines.cs` with `ByOwner(TurnReport report, Func<UnitId, string> name)`, which returns the lines for each `Owner`:
   - Damage is `OwnDamage` plus `EnemyDamage`, for a player and for an observer. `EnemyDamage` already holds only what the seat may know, so do not filter it again and do not add to it.
   - Leave out each unit that `OwnLosses` or `EnemyLosses` also names. Count each unit once, in the order of its first hit.
   - Weather comes from `report.Weathered`, with the same two rules. A unit that was hit and worn is on both lines.
3. `TurnSummary.Build`: put these lines into `extra` **before** the missile, fortification and hex lines, so they follow the cause lines. `ObserverTurnSummary` needs no change, because its merged report already holds every side's damage once.
4. `UpdateLines.Strength`: remove the damaged and worn lines, keep the repaired line, remove the `own` parameter, and rename the method to `Repaired`.

### Turn Playback for Observers

**Today.** P steps back through world turns. A player's step shows the turn popup from the step's own `view.Own.LastTurn` (`MatchReports.ShowStep`). An every-side step shows nothing, because `AllSidesView` has no report and the step carries none.

**Where the data is.** The match file already holds it. For each resolved turn, `TurnRecording` writes one `StrategicResolution` row with `StrategicResolutionFacts.Reports`, which is every seat's `TurnReport`, under the step of the turn before. `ReplaySteps.Build` already reads that row for the playback and drops the reports. So the match file format does not change for this. The host and the protocol do.

1. `ReplayStep` (`AgentWars.Host/Replay`) and `ReplayStepUpdate` (`AgentWars.Host/Protocol`) each get `ImmutableArray<TurnReport> Reports { get; init; } = [];`.
2. `ReplaySteps.Build` fills it from the row only when `viewer.IsEverySide`. A seat's step carries none, so a player's Playback shows what it shows today. Treat a default array as empty.
3. `ReplayRequests.StepUpdate` copies it. An answer over the line limit fails the whole step, so when the answer with reports is too large, send the step without them, which gives a step with no popup. Put that choice in a small `internal static` method, so a test can reach it.
4. `HostMessageLimits`: also require `Within(step.Reports, MaxSeats)`.
5. **Protocol.** Raise `SignInProtocol.Number` from 5 to 6 here. Phase 6 changes the views under the same number. Run the host tests with `FullyQualifiedName~SignIn|FullyQualifiedName~RemoteConnection` and `Category!=TwoProcess`.
6. Client: `HostReplaySource` copies `Reports` into its `ReplayStep`. `ReplayStepFrames`, `ReplayFrameInput`, `ReplayFrameBuilder` and `ReplayFrame` carry `Reports` and the step's `Births` through. `FileReplaySource` needs no change.
7. Add `AgentWars.Presentation/Reports/StepSummary.cs`: the summary of one step. It is `TurnSummary.Build` when the view has `Own.LastTurn`, and `ObserverTurnSummary.Build(reports, context)` otherwise. `MatchReports.ShowStep` takes the reports and uses it. `ReplayDialogs.Turn` notes the frame's births first (`NoteBirths`), so a unit lost before this client loaded the match still shows its flag.
8. Stepping back still only shows the toast. `ShowStep` files nothing and marks nothing read.
9. **Beat popups in Playback** must name sides for an observer, as live ones do after phase 5. `BeatReplay` gets its viewer from `_live.Shown?.Viewer`, which is the View as seat for an observer, so it would say "Your Losses". In `LiveReplay.cs:156`, pass null when the shown board is observing.

| Case | What the Popup Shows |
|---|---|
| Observer, View as all sides | Every side's losses and damage, under side names |
| Observer who picked one side in View as | The same. Playback ignores View as and draws every side (`ReplayRequests` answers every observer with every side), and the popup matches the map. The live popup, by contrast, holds that seat's report only |
| Player | Its own seat's report, as today |
| Finished match, replayed from its file | Every side, also for the host or solo player, because those steps already show every side |
| Match recorded before step losses | Losses without damage lines, because the stored reports hold no damage |
| Match recorded with step losses, before this change | Losses and damage, because the stored reports already hold both |
| A turn with no `StrategicResolution` row, the first recorded turn, or a turn with nothing to report | No popup |
| Recording of the Electron game | No change. It opens through `ReplayScreen`, which shows no popup |

A replayed turn's popup still lacks the "destroyed in battle" lines and the unseen-battles sentence, as a player's does today. Beat Playback shows a battle's losses.

### Tests

- `StepLossSummaryTests`: replace the expected damaged and worn lines. Cover a player who sees an enemy unit's damage under the enemy's title, a unit that was damaged and lost (only under losses), one unit hit twice (named once), and a side with damage only.
- `ObserverTurnSummaryTests`: two sides' damage lands under two titles, once each.
- `LossLinesTests` must pass unchanged.
- `StepSummaryTests`: a seat's view uses its own report and ignores any others, an every-side view gives each side its title, and no report gives null.
- `ReplayStepsTests`: an every-side step carries every seat's report of the turn, a seat's step carries none, and the first turn carries none.
- `ReplayMessageTests`: the reports survive a round trip, and more reports than seats are refused.
- `ReplayRequestTests`: an answer over the line limit goes without its reports.

### Documents

- `doc/ux/notifications-and-feedback.md` and `doc/ux/reports-tab.md`: the new lines, and the known deviation that the reference has no damage lines because it has no step losses. In the first of them, also the turn toast of an observer's Playback.
- `doc/how-to-play.md`, only if it describes the old lines. Search for "worn by weather" and "damaged:".
- `doc/ux/replay-panel.md`: an observer's turn step shows the popup with every side (today it says the observer gets none), also over a finished match, and whatever View as says. Stepping still files nothing. Recordings are unchanged.
- `doc/architecture-v1.md` and `doc/multiplayer-v1.md`: protocol 6 and why.

## Phase 5: Beat Loss Popups for Observers and Watchers

### Today

`BattleHost.Apply` calls `HumanBattle.BeatStarts` only when the viewer fights in the battle. That method also builds the loss report. So observers, and players who watch another battle, get no popup and no Reports entry. The Electron game does show one after an AI-only beat.

### Work

1. `HumanBattle.BeatStarts`: do the tally and `wiring.Orders?.Resolved(after)` only when `IsParty(before)`. Build and file the report in every case. Correct the comments of the class and the method.
2. `BattleHost.Apply`: call `_human.BeatStarts(...)` without the `IsParty` condition, in both places (a normal beat, and the last beat with its `BattleOutcome.Choose` view). The file must not grow past 600 lines, and this makes it shorter.
3. The viewer that `BeatReportInput` takes is `null` when `world.Observing`, and `world.Viewer` otherwise. Then an observer reads "Gaul Losses" and never "Your Losses".
4. Check that `parts.Reports()` is set and that `MatchReports.OnView` has run for an observer before the first beat, because `FileBeat` returns early without a map. Report it if not.
5. A beat with nothing to report shows no popup, as now. Leave the playback's fog filter alone: the host already cuts a watcher's playback in `BattleWatch.Playback`.

### Tests

- `BattleReportTests`: with a null viewer, every section carries its side's name and none says "Your Losses".
- The calls in Godot are plain wiring and need no unit test.

### Documents

- `doc/ux/notifications-and-feedback.md` (Strategic and Tactical Differences, Known Deviations), `doc/ux/reports-tab.md` and `doc/ux/resolution-playback.md`: every viewer of a beat gets the popup and the Reports entry. Remove the deviation that says an observer gets none.
- `doc/how-to-play.md`, where it describes watching a battle.

## Phase 6: Sub-Units Carry Lost Steps

This phase adds the data and changes no rule. Every value stays 0 in play until phase 7.

### Work

1. `SubUnit` (`AgentWars.Core/Battles/SubUnit.cs`): add `int StepsLost { get; init; }`.
2. **Match file.**
   - `StoredSubUnit` in `StoredBattle.cs` gets `public int StepsLost { get; init; }`, not another positional member. The record already has 8, and rule 10 wants `init` properties past 6. A file without the value reads it as 0. Leave the positional members as they are.
   - `BattleJson` writes and reads it. Refuse a value below 0, or one that is not below the most hits of the type with step losses on (armor and naval 0 to 2, infantry and air 0 to 1, missile 0), with a `MatchStorageException` in the style of its neighbors.
   - Raise `MatchFileSettings.FormatVersion` from 11 to 12. Add an empty `FromVersion11` step to `MatchFileUpgrade`, with a comment that says why it is empty: the new value is inside the battle's JSON and is 0 when it is missing.
3. **Views.** `BattleUnitView` (`AgentWars.Core/Views/BattleView.cs`) gets `int StepsLost { get; init; }`. `BattleViews` fills it for every side. `BattleWatch.View` keeps it for each sub-unit that the watcher sees.
4. **Protocol.** `SignInProtocol.Number` is already 6 from phase 4. Do not raise it again. The views of this phase are part of 6.
5. **Copies.** Each place that builds a `SubUnit` from a view row must copy the value: `BattlePlanning.cs:123` and `BeatReport.cs:100`. Search for `new SubUnit(` to find any others. Code that uses `with` keeps the value by itself.

### Older Files

| Case | What Happens |
|---|---|
| A file from before this change, saved mid-battle | Its sub-units load with 0 lost steps, so they are undamaged |
| The same, with a parent that entered damaged and brought fewer sub-units | It keeps the sub-units it has, whole, and gets no new ones. Phase 8 caps what the parent can have at the end |
| A file from this change on | Damage is kept through a save, a load, an autosave and the beat replay |

### Tests

- `BattleJsonReadTests`: a round trip keeps lost steps, a row without the value reads as 0, and a value that is too large or negative is refused.
- `Support/StoredBattleStates.cs`: give a sub-unit a lost step, because the storage coverage test needs every stored member to vary.
- `MatchFileUpgradeTests`: 11 becomes 12, a version 11 file with a battle loads, and the tests that refuse a newer file now use 13. `DiplomacyConfigTests` checks the version number too. Search the tests for `11` next to `user_version` and `FormatVersion`.
- `BattleViewsTests`: the value reaches a party's view and a watcher's view.

### Documents

- `doc/save-files.md` (version 12, and what an older mid-battle file gets) and the version list in `doc/architecture-v1.md`.
- `doc/architecture-v1.md` and `doc/multiplayer-v1.md`: add the sub-unit damage in views to what protocol 6 holds.

## Phase 7: Hits Wear Sub-Units Down

### The Rule

It is the world map's rule (`CombatHits`), applied to sub-units:

1. The casualty order picks the type that takes a hit (`CombatValues.CompareCasualtyOrder`).
2. Within that type, the hit goes to the sub-unit with the most hits left. In a tie, the first in the given order takes it.
3. A fortification absorbs the hit before any sub-unit does, where it does so today.
4. A sub-unit with more than one hit left loses one step and stays. Otherwise it is destroyed.
5. Damage changes no attack, defense, movement or range. Nothing is repaired during a battle, and weather wears nothing down.
6. A loss that is not a hit destroys outright, as now: cargo that goes down with its carrier, a failed ferry, and air units on a destroyed airport.

With the option off every sub-unit has one hit, so rule 4 always destroys and rule 2 picks the same victim as today.

### New Types in `AgentWars.Core/Battles/Fire`

- `SubUnitDamage(SubUnitId Unit, Owner Owner, HexCell Cell)`: a readonly record struct, one row for each step lost. `Cell` is where the sub-unit stood.
- `SubUnitHits`: a mutable ledger for one phase of a beat, built from `MatchSettings`.
  - It keeps the **absolute** steps lost by sub-unit ID, and falls back to the row's own `StepsLost` for a sub-unit that it has not hit. So a stale row and a fresh row give the same answer, and no hit counts twice.
  - `HitsLeft(SubUnit)`.
  - `NextVictim(IEnumerable<SubUnit> candidates)`: rules 1 and 2, or null when there is none.
  - `bool Hit(SubUnit victim, HexCell cell)`: rule 4. It returns true when the victim is destroyed. Otherwise it adds a damage row and returns false.
  - `Write(ImmutableArray<SubUnit>)`: the same units in the same order, with their current steps.
  - `Damage`: the rows in order.

Write `SubUnitHitsTests` first, covering each member with the option on and off.

### Where Hits Land

| Place | Change |
|---|---|
| `BattleMelee.Duel` | Both sides roll before anyone is removed, as now. Then for each hit: take `NextVictim` of the side's living sub-units, `Hit` it, and remove it from the living list only if it was destroyed. Hits on the defenders are applied first, as now |
| `BattleMelee.Free` | The victim is `NextVictim(remaining[chosen])`, and it leaves `remaining` only if destroyed. The draw stays `dice.Next() * <count of living sub-units>`. With the option on there can be more draws than today, which is correct |
| `BattleMelee.Finish` | **Trap:** it returns early when no one was destroyed. That path must still write the damage into the battle. Survivors go through `Write` in both paths |
| `BattleRangedPhase` | One ledger serves all groups of the phase, because a sub-unit can be hit by one group and again by the next. `TakeHits` and the return fire loop use `NextVictim` and `Hit`, after the soak. Return fire still picks the cell with the most living attackers first |
| `AirStrikeUnits` | A hit costs the victim one step, after the soak. Anti-air: a success costs the aircraft one step, and the next defender still fires, until the aircraft is destroyed. Today the loop stops at the first success, so it may now stop only when the aircraft is marked |
| `BattleInfrastructure` | A successful counter-fire roll costs the striker one step. The roll is always made, as now, but a striker that the same strike already marked, with the air units of a destroyed airport, takes no damage row |
| `BattleAirDrops.ShotDown` | Each anti-air success costs the carrier one step, and the next defender still fires, until it is destroyed. A carrier that survives lands its infantry as now and keeps its damage |
| `BeatActivityPolicy.EnemyActed` (`AgentWars.Core/Consultations`) | A `Damaged` row of the consulted side also counts as the enemy having acted. Without this, an AI commander whose sub-unit was only damaged by return fire or anti-air fire is not consulted again, where today's kill would have consulted it. With the option off there are no rows |
| `AirRangedRun` | It owns one `SubUnitHits` for the air strikes, drops and ranged fire, and passes it on. **Trap:** `Flush` returns early when nothing was marked. Write the damage into `_sub` before that check, and again after the drops and in `Fight` |

More points:

- `AirRangedRun` has 588 lines. Keep the additions to a few lines and leave the logic in `SubUnitHits`.
- `AirStrikeUnits.Resolve` and `BattleInfrastructure.Strike` take `(Dice, Casualties)`. Add the ledger to that tuple, so no argument is added. `BattleRangedPhase.Run` does the same with `(Dice, Soak)`, and `BattleAirDrops.Resolve` takes it as a fifth argument.
- `BattleKill` rows and `Removed` rows stay for destroyed sub-units only. Ranged fire still makes rubble only where direct fire destroyed a sub-unit.

### The Beat's Record

- `MeleeResult` and `AirRangedResult` each get `ImmutableArray<SubUnitDamage> Damaged { get; init; } = [];`.
- `BeatPlayback` gets the same `Damaged`: first the fire's rows, then the melee's. The default `[]` lets older stored beats load.
- `BattleWatch.Playback` keeps only the rows whose cell the watcher sees. **This is a fog of war rule. Test it.**
- `BattleOutcome.After` (`AgentWars.Presentation`) predicts the view after the last beat. Add one lost step to a living unit for each of its rows.

### Text That Is Now Wrong

- `StrengthRuleText.BattleStepLosses` says "A sub-unit still falls to one hit." Replace that sentence with: `A sub-unit takes the same number of hits as a unit of its type: infantry 2, armor 3, naval 3, air 2, missile 1. The casualty order still picks the type that takes a hit, and within that type the hit goes to the sub-unit with the most hits left. A fortification takes a hit before any sub-unit does. A damaged sub-unit fights at full strength, and nothing is repaired during a battle.` Take the numbers from `UnitStrength.MaxHits`.
- Leave its sentence about fewer sub-units for phase 8, because it is still true here.

### Tests

Use `ScriptedRandomSource`, as the neighboring tests do. With the option on:

- `BattleMeleeTests`: one hit damages and destroys no one, and **the damage is in the returned battle**. Two hits on two armor damage both. Hits beyond one step destroy. A three-sided melee keeps a damaged victim in the draw.
- A new `BattleRangedStepLossTests`: two groups fire at one cell and the second finds the damage of the first. A fortification absorbs before a step is lost. Return fire damages an attacker.
- `AirStrikeTests` and `BattleAirDropsTests`: two anti-air successes are needed to destroy an aircraft. A drop whose carrier was hit once lands, and the carrier stays damaged. Counter-fire costs one step.
- `AirRangedPhaseTests`: an air strike and then ranged fire on the same armor cost two steps, and `Damaged` has both rows.
- `BattleWatchTests` or `BattleViewsTests`: a watcher gets no damage row from a hidden cell.
- `BattleOutcomeTests`: the predicted view shows the damage.
- `BattleConsultsTests`: a side whose only change on a beat is a damaged sub-unit of its own is consulted. `ExportedBattleConsultTests` pass unchanged.
- With the option off, existing expectations in `Battles/Fire`, `Battles/Air` and every `Exported…Tests` class under `Battles` must pass **unchanged**. Run them all.

### Documents

- `doc/combat-rules-v4.md`: §12.2 ("A sub-unit still falls to one hit"), §12.5 (hits, soak, return fire, air strikes, drops, counter-fire), and the list of differences from the reference near the top. Where it describes when a commander is consulted after a beat, add the damaged sub-unit.
- `doc/how-to-play.md` ("Units in Battles"): sub-units take the same hits as their unit.
- `doc/ai-commander-prompts/tactical-prompt.md`, the Step losses row.

## Phase 8: Entering and Leaving a Battle

### Entering

With the option on, a unit brings its full number of sub-units (infantry 8, armor 4, naval 4, air 3, missile 1), and each starts with the parent's lost steps. The parent's own `StepsLost` does not change during the battle.

### Leaving

A parent with no sub-unit left was destroyed during the beats, as now. For every other parent:

1. Add up the hits left of its living sub-units.
2. Add the hits it entered with for each sub-unit that found no room (full number minus the number placed), because that sub-unit was never hurt.
3. Read the parent's hits left from the table.
4. Never give it more than it entered with.

| Type | Full Total | 3 Hits Left | 2 Hits Left | 1 Hit Left |
|---|---|---|---|---|
| Armor and naval | 4 × 3 = 12 | 10 to 12 | 7 to 9 | 1 to 6 |
| Infantry | 8 × 2 = 16 | — | 9 to 16 | 1 to 8 |
| Air | 3 × 2 = 6 | — | 5 to 6 | 1 to 4 |
| Missile | 1 | — | — | 1 |

**Check: a unit that takes no damage leaves as it entered.**

| Type | Entered With | Total on Entry | Table Gives |
|---|---|---|---|
| Armor and naval | 3 | 4 × 3 = 12 | 3 |
| Armor and naval | 2 | 4 × 2 = 8 | 2 |
| Armor and naval | 1 | 4 × 1 = 4 | 1 |
| Infantry | 2 | 8 × 2 = 16 | 2 |
| Infantry | 1 | 8 × 1 = 8 | 1 |
| Air | 2 | 3 × 2 = 6 | 2 |
| Air | 1 | 3 × 1 = 3 | 1 |
| Missile | 1 | 1 | 1 |

**Check: a parent never gains hits.** The total can only fall during a battle, and a smaller total never gives more hits. So the result is at most the value in the last column. The cap in step 4 matters only for an older mid-battle file, where a parent with 2 hits left can have three whole armor sub-units: 9, plus 2 for the missing one, makes 11, which reads as 3 and is capped at 2.

Whole survivors give the same result as today: 3 of 4 whole armor is 9, so 2 hits, and 2 of 4 is 6, so 1 hit.

### Work

1. `BattleStrength`: remove `SubUnits` and `Count`. Rewrite `HitsLeftAfter(UnitType type, int enteredHitsLeft, int totalHits)`. It starts at the entered hits and goes down while the total is at most the most that leaves one hit fewer. Those limits are named constants: armor and naval 6 for 1 hit and 9 for 2, infantry 8 for 1, air 4 for 1.
2. `BattleRanges.SubUnitCountForOwner`: use `SubUnitCount(type)` for each unit and remove the `settings` parameter. Its caller is `BattleOffers`. An AI-only offer then compares the sub-units that each side really brings.
3. `BattleStart.PlaceParent` (lines 178 and 251): place the full number, with `StepsLost = parent.StepsLost`. The parent's value is 0 when the option is off.
4. `BattleEnd.WriteBackSteps` and `Worn`: use the four steps above. `InitialPlaced` gives the number placed. When it has no entry for a parent, count the sub-units as all placed.
5. `ServiceBattleCredit` counts the steps a parent lost as hits taken. It needs no change. Check it with the existing test.
6. The battle header's force bar counts sub-units under the caption "Sub-units in battle". It stays a count. A damaged unit now adds its full number, which is what is on the field.
7. **Prompts:**
   - `StrengthRuleText.StepLosses`: the last sentence becomes `A damaged unit brings all its sub-units into a tactical battle, each with the hits the unit has left.`
   - `StrengthRuleText.BattleStepLosses`: the sentence about fewer sub-units becomes `A unit that entered this battle damaged brought all its sub-units, each with the hits the unit had left.` The sentence about the end becomes `After the battle a unit's hits left follow from all the hits its surviving sub-units have left, and no unit is removed while one of its sub-units survives.`
   - Remove `BattleCounts`.
   - `BattleCoachingText` (line 163), with step losses: `Either ending keeps every world-map unit that still has a sub-unit standing: it loses hits to match the hits its sub-units lost, but it is not removed.`

### Tests

- `BattleStrengthTests`: replace both tables. Cover every row of the two tables above, the edges 12, 10, 9, 7, 6 and 1 for armor, 16, 9, 8 and 1 for infantry and 6, 5, 4 and 1 for air, and one test that walks every type, every entered strength and every total from 1 to full, and checks that the result is between 1 and the entered hits and never rises as the total falls.
- `BattleStartTests`: damaged armor brings 4 sub-units with its lost steps. With the option off nothing changes.
- `BattleEndTests`: an exit without damage changes no parent, at each strength. Damage without a destroyed sub-unit can cost the parent a step. A sub-unit without room counts as unhurt. The case of the older file is capped. Keep the existing step loss and service record tests, with their expected values worked out from the table.
- `OfferTests` and `BattleRangesTests`: the counts ignore damage.
- `StrengthAiTests` and `BattleExitStepLossTests`: the new sentences.
- Run the exported battle tests again. They must pass unchanged.

### Documents

- `doc/combat-rules-v4.md`: line 206, §12.1 (AI-only offers), §12.2 (replace the table of counts), §12.9 (the new steps and table) and §15 if it lists the constants.
- `doc/how-to-play.md`: lines near 254 ("it brings less to a battle"), 408, and the table in "Units in Battles".
- `doc/save-files.md`: the end of an older mid-battle file.
- `doc/ai-commander-prompts/strategic-prompt.md` and `tactical-prompt.md`: the rows on step losses and the exit bullet (line 291).

## Phase 9: Damaged Sub-Units in the Beat Popup

### Work

1. `BeatReport.Build`: add a `Damaged: …` line for each owner, right after the cause lines and before the fortification lines, with `LossLines.UnitLine` from phase 4.
   - Take the rows from `playback.Damaged`. Name each sub-unit once, in the order of its first hit.
   - Leave out every sub-unit that was destroyed in the same beat: those in `RangedRemoved`, `MeleeRemoved` and `AirRemoved`, and those that the summary of `TacticalLosses` lists.
   - Encode the IDs with `TacticalLossIds.Encode` and name them with `BattleLabels.Of`, as destroyed sub-units are, so flags and grouping work.
2. A beat with damage and no destroyed sub-unit now has a report, so it shows the popup.
3. Beat replay builds its text with the same method (`ReplayDialogs.Beat`) and needs no change.

### Tests

- `BattleReportTests`: damage only gives a report. A sub-unit damaged and destroyed in one beat is only under losses. Two hits name it once. More than 3 of a type are grouped. A null viewer gets side names. `TheBeatReportHasTheLossSectionsAndNoStandInId` still passes.

### Documents

- `doc/ux/notifications-and-feedback.md`, `doc/ux/reports-tab.md` and `doc/ux/resolution-playback.md`: the damaged line for beats.

## Phase 10: Damage Shown on Sub-Units

Reuse `CrackLevels`, `DamageMarks` and `StrengthText`. Copy how `MapBoard.cs:164-167`, `StackCalloutModel.cs:140` and `UnitBonusTips.cs:118-122` do it on the world map.

### Work

1. **Cracks.** `BattleUnitBoard.Create` takes the match's `MatchSettings` as a sixth parameter, `MatchSettings? settings = null`, and sets each `BoardUnit`'s `StepsLost` and `Crack`. Null means no marks. `BattleHost.BoardOf` passes `_world.View?.Settings`. Find the beat replay's call and pass the settings there too. Keep `BattleHost.cs` within 600 lines.
2. **Callout.** The battle overload of `StackCalloutModel.Create` has no marks. Give it the match's settings as a sixth parameter, because `DamageMarks.Of` needs them, and give its rows the `DamageMark`, and no weather mark, because weather wears nothing down in a battle. `AgentWars.Godot/Play/CalloutHost.cs` chooses the overload.
3. **Tip.** `BattleHexTooltip.UnitTip` gets the Strength line with the damage mark, such as `2/3`, from the sub-unit's own lost steps and with no repair price. Do not take the parent's strength from `UnitBonusTips`: it is the value from before the battle. Both a fighter's tips (`BattleWiring.cs:165`) and a watcher's (line 191) need it.
4. After a beat, a damaged piece cracks when the new view is shown, after the dice. Check that `BeatScript` needs no change for this, and do not add an animation.
5. With the option off, or for a missile, nothing new is shown.

### Tests

- `BattleUnitBoardTests`: steps and crack for damaged and whole sub-units, for an enemy's, and none with the option off.
- The callout model's tests: the mark on a damaged sub-unit's row and no weather mark.
- `BattleTooltipTests`: `2/3` for armor with one lost step, and no line with the option off.

### Documents

- `doc/ux/stack-callout.md`, `doc/ux/hex-tooltips.md`, `doc/ux/map-surface.md` (cracks) and `doc/ux/tactical-battle-controls.md`.

## Phase 11: What AI Commanders Are Told, and the Last Check

With the option off, every prompt and tool answer must stay the same to the byte. The exported prompt tests check that.

### Strengths

1. `UnitBonusFields.AddStrength` takes a `MatchUnit`. Add an overload that takes the type and the steps lost, and let the first call it.
2. `BattleAssessments`: add `hitsLeft` and `hits` in `WithFields`, for the consulted side's sub-unit. **Trap:** `Scan` is cached for a stack of the same cell and type, so the unit's own strength must not go into it. Rows about nearby enemies are inside `Scan` and can hold the enemy's strength, because they do not depend on the unit. Unit Status shows its Strength column when these fields exist. Check it in a test.
3. `BattleAssessTool`: the same fields on its rows about sub-units.
4. `BattleSituationSections.EnemyRoster`: with the option on, a sub-unit reads `<id> (armor, 2/3) at <code>`.

### Odds

1. `EstimateUnit.HitsLeft` defaults to 1. `BattleEstimateField.Convert` sets it from the sub-unit, and `BattleEstimateTool.Assumed` sets it to the type's most hits, as `EstimateSides.cs:287` does.
2. `BattleEstimateTool.Ranged` and `Melee`: call the `EngagementOdds.Predict` overload that takes ladders, exactly as `EstimateCombatTool` does. Ranged attackers are grouped by cell, and all others are not. Make `EstimateCombatTool.Ladder` internal and share it.
3. `BattleOdds` and the player's order tips (`BattleOrderTips.OddsOf`) use this tool, so they follow by themselves. `BattlePlanning` must build its state with the match's settings and the sub-units' steps, or a player's tip shows the wrong odds. Prove it with a test.

### Tests

- `BattleEstimateToolTests`: replace `StepLossesChangeNoBattleEstimate`. With the option off the answer is as before. With it on, one infantry's chance to eliminate whole armor with one shot is 0, and against armor with 1 hit left it is the old value.
- `BattleBriefingTests`: the Strength column and the roster's strengths with the option on, and two sub-units of one stack with different strengths.
- `BattleAssessTool`'s tests: the new fields.
- `BattleTooltipTests`: the kill chance in a player's fire tip uses the target's hits left.
- `ExportedBattlePromptTests`, `ExportedBattleSystemPromptTests` and `ExportedBattleBriefingTests` pass unchanged.

### Documents

- `doc/ai-tools.md` (line 63 says that the battle estimate is unchanged), `doc/ai-commander-prompts/variants.md` and `doc/ai-commander-prompts/tactical-prompt.md`.

### Last Check of the Documents

1. Search `doc/`, `README.md`, `AGENTS.md` and the code comments for: `one hit`, `fewer sub-units`, `BattleStrength`, `falls to one`, `brings less`, `format version`, `protocol`, and `observer` near `toast`. Correct what this work made wrong.
2. `AGENTS.md` describes step losses in **The Project**. Add one sentence that sub-units take step losses in battles too.
3. Add no release note file. A release writes its own.

## Phase 12: Effort Numbers for a Branch That Is Not Merged

The pull request stage counts this feature's time and tokens before its pull request exists (see **Commit, Push, and Open the Pull Request**). A trial of `tools/effort_stats` and `tools/doc_charts` on scratch copies, with a made-up entry for this branch, ran without an error and drew all five charts. It showed two gaps:

- The tool needs a pull request number, which this branch will not have. A made-up number would land in the committed CSV files.
- `tokens-by-kind-and-model.png` cuts off its legend. This feature adds a fifth model, Opus 5.6, and the third legend row falls below the picture.

### Work

1. `tools/effort_stats/inputs.py`: `PullRequest.number` becomes `int | None`, and `"number": null` is read as None. A missing `number` key is still an error. Such an entry stands for a branch that is not merged yet, and its `mergedAt` is the moment where the count stops. Error messages that name the pull request name the branch when there is no number.
2. `tools/effort_stats/rows.py` and `output.py`: the row's `pr` column stays empty, which `_milestone_rows` already does for None. `last_pr` is the number of the last merged pull request that has one, and empty when none has. The cut-off, the calendar's end and the hours need no change, because they read `mergedAt`.
3. `tools/doc_charts/shaping.py`: add `"Godot 4.8 upgrade"` at the end of `STAGE_ORDER`. An unknown stage already lands there, but the order should be stated.
4. `tools/doc_charts/plotting.py`, `kinds_and_models`: make room below the axes for as many legend rows as the longer legend has, at two columns. Add two colors to `MODEL_COLORS`, so that a sixth or seventh model does not repeat one. Draw nothing else differently.
5. Do not change `doc/data/`, `doc/media/` or the README's numbers here.

### Tests

- `tools/tests/test_effort_stats.py`: an entry with a null number counts its hours and tokens up to its `mergedAt`, leaves `pr` empty, and leaves `last_pr` at the last numbered pull request. A call after that moment is only in `after_cutoff_calls`. An entry with no `number` key is refused.
- `tools/tests/test_doc_charts.py`: the new stage comes after "Fixes and cleanup" and before the unattributed row, in the shares and in both stacks.
- Run `python -m unittest tools.tests.test_effort_stats tools.tests.test_doc_charts`.
- The checks never install matplotlib, so look at the legend by hand: draw the charts from a scratch copy of `doc/data` in which `effort-by-model.csv` has rows of five models, into a scratch folder. Every legend row must be inside the picture.

### Documents

- `tools/effort_stats/README.md`: the null number under **What It Reads**, and that a count can stop at a moment before the merge under **How the Numbers Are Counted**.

## The Map Effects: What Phases 13 to 18 Share

Read this section before phase 13. The user approved all five effects, all on by default, each with its own switch, for the map to be easier to read and more exciting to look at. The reference has none of them, so each is a deliberate difference and goes under **Known Deviations** in `doc/ux/map-surface.md`, in the list of the user's decisions.

| Phase | Effect | `LookEffect` and its place in the enum | `effects-off=` name | World map | Battle |
|---|---|---|---|---|---|
| 13 | Glowing territory borders | `Glow`, after `Blocks` | `glow` | Yes | No |
| 14 | Dimming of explored hexes out of sight | `Dimming`, after `Materials` | `dimming` | Yes | No |
| 15 | Front lines | `FrontLines`, after `LostCoins` | `frontlines` | Yes | Yes |
| 16 | Seasonal light | `Season`, after `Shadows` | `season` | Yes | Yes |
| 17 | Miniature-look blur | `Miniature`, after `Shimmer` | `miniature` | Yes | Yes |

The `effects-off=` names are not a list of their own: `MapLaunchOptions.ParseEffects` and `EffectSet` compare a word with the enum's name, ignoring case. So the enum entries must be named exactly as above.

**One commit for each effect.** The only shared commit is the small one that opens phase 13. It changes no picture and no behavior, and it is never reverted. Each commit holds the whole effect: code, shader, switch, Settings row, tests and documents. It must be possible to revert any one of them and keep the others. So:

- Put each enum entry and its `EffectRows` row where the table says. The places are apart, so that reverts do not collide. The settings file stores names and not numbers, so the order is free (`EffectSet`).
- Do not make one effect use a class, uniform or texture that another effect added. A few repeated shader lines are fine. So each effect's sampler and switch uniforms are its own.
- Keep each effect's shader code in an include or shader of its own. Only the call goes into a shared shader.
- A list that stands on one line cannot take entries from two effects, because a revert of one then conflicts. The first commit of phase 13 splits the one in `MapDrawOrder`. In a document, such a conflict is accepted.
- Two effects must not change the same line or neighboring lines of a code file. Leave at least one line of older code between their additions. The likely places are the include list of `terrain.gdshader`, `MatchMap.Show`, `BattleMap.Show`, the end of `MapScene`'s build, `MapScene.Follow` (front lines and blur), and the lists in `EffectSetTests` and `MapDrawOrder`.
- Comments that stand on one line count too. Do not add an effect to the class remarks of `MapDrawOrder` or `EffectRows`, or to the summary of a shared method: describe it on the effect's own constant, property or method.
- Put each effect's new tests in a test class of its own, not at the end of an existing one. Only tests whose expected values change are edited in place.

### What a Trial Showed

A scratch copy of this branch drew all five on Godot 4.8. Nothing of it is in the repository. What it proved, and what did not work, is in each phase. The numbers in the phases are the ones that looked right, so start from them.

Frame times in that trial, in ms, on the GTX 1060 at 1,920 by 1,080. This is one run each, and the machine was also running a virtual machine and other programs. "On" had glow, dimming with dimmed models, the season and the blur. It did not have the front-line overlay in its final form.

| Map, view | GPU average, off | GPU average, on | Frame average, off | Frame average, on | 99th percentile, off | 99th percentile, on |
|---|---|---|---|---|---|---|
| Global, wide | 21.3 | 21.3 | 21.8 | 21.8 | 29.1 | 27.9 |
| Global, middle | 17.2 | 18.1 | 17.7 | 18.5 | 21.6 | 22.3 |
| Global, close | 17.5 | 18.5 | 18.0 | 18.9 | 21.5 | 21.6 |
| Global, closest | 11.6 | 12.2 | 12.0 | 12.7 | 14.6 | 15.7 |
| Western Europe, wide | 14.6 | 15.1 | 15.1 | 15.5 | 19.0 | 20.4 |
| Western Europe, middle | 17.3 | 18.4 | 17.7 | 18.9 | 20.9 | 21.1 |
| Western Europe, close | 13.5 | 14.6 | 14.0 | 15.1 | 16.5 | 17.5 |
| Western Europe, closest | 9.7 | 10.7 | 10.2 | 11.1 | 13.4 | 13.5 |

So the effects cost about 1 ms where they show, and nothing measurable in the global map's wide view. That view was slow that day **without** them: earlier runs averaged about 15 to 16 ms there. A busy machine moves the 99th percentile much more than the effects do.

### Measuring Each Effect

The user allows a relaxed target on this machine. It is a 99th percentile of about 20 to 25 ms in the global map's wide view, and no visible stutter.

1. Make two match files once, in the run's scratch folder, and use copies for every phase:

   ```powershell
   dotnet run --project AgentWars.Host -- local --seats human,ai,ai,ai,ai,ai --map global --turns 40 --seed 1 --matches $scratch/gl --logs $scratch/logs
   dotnet run --project AgentWars.Host -- local --seats human,ai,ai,ai --map western_europe --turns 40 --seed 1 --matches $scratch/we --logs $scratch/logs
   ```

2. Close no program of the user's. Note what else uses the processor or the graphics card.
3. Run each file three times with the effect on and three times with it off, in turn (on, off, on, off), never all of one first. One run takes about 40 seconds. Switch the effect with its `effects-off=` name in the same build:

   ```powershell
   & $env:GODOT_PATH --path AgentWars.Godot -- load=$scratch/gl/<file>.sqlite matches=$scratch/m measure=$scratch/on-1.json
   & $env:GODOT_PATH --path AgentWars.Godot -- load=$scratch/gl/<file>.sqlite matches=$scratch/m measure=$scratch/off-1.json effects-off=glow
   ```

   Use a scratch `APPDATA` and `LOCALAPPDATA`. Read `refusal` in each file: a refused run also exits with 0.
4. Compare the medians for each view, and report them in your summary.
5. **Stop and ask the user** when, in any view, one effect adds more than 1.5 ms to the median average, when all together add more than 3 ms, or when the 99th percentile passes 25 ms with the effects on and not with them off. Look for a fault first. Never switch an effect off, weaken it or change a default to pass.
6. When the 99th percentile is over 25 ms with the effects off too, the machine is too busy to judge the target. Say so, compare the averages, and leave the target to the measurement on a quiet machine in **Try the Feature**.

### Rules for All Five

- **Hidden information.** An effect reads only the board that the view gave (`MapBoard`, `BattleUnitBoard`). It never reads the match state, the other seat's view or a log. What the board does not know, the effect does not show.
- **One place draws a board.** `MatchMap.Show` draws live turns, turn Playback, an observer's View as and a recording of the Electron game. An effect that is wired there works in all four, from that board. A recording, and the Playback of a finished match, always show every side with no fog, so they hold no sightings. `BattleMap.Show` is the one for battles.
- **Animations do not call `Show`.** While a turn or beat plays back, `ShowMoment` moves the units and the last board stays drawn. The new board, with its glow, dimming, front lines and season, arrives when the playback ends, as territory and damage do now. Do not wire an effect to `ShowMoment`.
- **`MatchMap.cs` has exactly 600 lines, and `MapScene.cs` (530) would pass 600 with three more layers.** The first commit of phase 13 makes room in both. `BattleMap.cs` has 564 and `TerrainView.cs` 567. New code goes in new classes. Do not add `partial` files to get under the limit (rule 09).
- **Switches.** Use `LookSwitches.IsOn(...)`, and `ILookSwitchLayer` for a node, so that a click in Settings applies at once.
- **Seat colors stay as they are.** Pieces, counts, names, panels, borders and marks are never dimmed or blurred. The haze already follows this rule (`terrain.gdshader`, the emission part).
- **Resources made in code** go to Godot through `HeldCalls`, `PutTexture` or a local with `GC.KeepAlive`, as in phase 2.
- **A new shader or script** gets a `.uid` file at the next `--import`. Commit it with the effect.
- **Draw priorities** are in `MapDrawOrder`, and a new constant also goes into its `All`.

### Checks for Phases 13 to 18

These add to **Checks in Every Phase**, which otherwise kept the client out. These phases draw things that no unit test sees.

1. `dotnet build AgentWars.slnx`, then `& $env:GODOT_PATH --headless --path AgentWars.Godot --import`. The load check (`tools/check_scene.py`) waits for the full tests.
2. The pictures that the phase names, with `screenshot=`. Look at each one. Search the run's output for `SHADER ERROR` and `ERROR`, because Godot exits with 0 after a shader error.
3. `EffectSetTests` and `MapLaunchOptionsTests` in every phase that adds a switch. `EveryLookHasARow` needs no change for a new row. Each effect's own test class checks that the effect is on with an empty saved set, that its `effects-off=` name switches it off, and, for front lines and the season, that its tip names Reduce motion.
4. The measurement above.

### Documents for Each Effect

- `doc/ux/map-surface.md`: the behavior, the entry under Known Deviations, the list of switchable effects (near line 344) and Code Entry Points.
- `doc/ux/settings.md` (line 19): the list of map effects, and for front lines and the season the sentence on what Reduce motion changes.
- `doc/architecture-v1.md`, under Relief: how it is drawn, in one bullet.
- `doc/how-to-play.md`: the map section (lines 101 to 117), in a player's words.
- `AGENTS.md`: the name in the `effects-off` row.

## Phase 13: Glowing Territory Borders

### What It Looks Like

Along each edge where a side's territory meets something else, the side's map color glows from the edge toward the middle of its own hex and fades out. Edges between two hexes of one side do not glow, so the glow outlines a whole territory. Two enemies side by side each glow on their own side of the line.

- An edge glows when the hex is known to belong to a seat, and the hex across is not known to belong to the same seat. That includes unclaimed hexes, hexes whose controller the seat does not know, Neutral's hexes and the edge of the map.
- Neutral's hexes do not glow. Neutral's near-black would look like a stain.
- The glow hides wherever the border hides, such as when the Control layer is off.
- It stands still, so Reduce motion changes nothing.

### Work

1. **Make room, in a commit of its own before the glow.** It changes nothing that a player sees, and it stays when an effect is reverted. If it were part of the glow, reverting the glow would conflict with the later effects.
   - `MatchMap.cs`: move the color list of `WarmUp` into a new method, `WarmPool.Colors(int sides)`, with a test that it returns Neutral's color and then one for each seat.
   - `MapScene.cs`: move its three layer lists (`_layers`, `_palettes`, `_switches`) and the sorting in `AddLayer` into a small class, `SceneLayers`, in a file of its own. Keep the order in which layers refresh, repaint and follow the switches. Let it also take a layer that only follows the switches, which the glow needs.
   - `MapDrawOrder.cs`: move `StreetGrid` to -28, and every constant from `StateBorders` to `Railways` down by one (to -26 to -21), which leaves -29, -27 and -20 free. Leave `HeatShimmer` at -30. Write `All` with one constant on each line. Search the code, shaders and `doc/` for anything that repeats one of the numbers. `MapDrawOrderTests` pass unchanged.
   - `EffectRows` (class remarks) and `EffectSetTests` (the comment of `EveryLookHasARow`) both say "Fifteen rows". Reword them without a number.
2. **`AgentWars.Presentation/Surface/CellEdgeTable.cs`**, built once for each map from the `SurfaceFrame` and the cells:
   - For each cell and each of its edges (`HexGrid.EdgesFrom`), the inward line in world units, relative to the cell's middle: a unit normal `(x, z)` that points out of the hex, and its distance from the middle. Use the first and last point of `HexGrid.EdgeBoundary`. On a wrapping map, bring both points to the middle's side of the world first.
   - The number of the neighbor, or -1 when the cell across is not on the map.
   - `Encode()`: floats for an RGBA32F texture of `cells + 1` columns and 6 rows. Column 0 is off the map, as in `CellLookTable`.
   - **Trap:** a pentagon has 5 edges. Its sixth row is empty, and an empty row must never be marked as glowing, or the shader divides by 0. Keep the edge count of each cell.
3. **`AgentWars.Presentation/Map/BorderGlow.cs`**: a pure method that takes the table and each cell's known controller, and returns one byte for each column with a bit for each glowing edge.
4. **`AgentWars.Godot/Terrain/BorderGlowLayer.cs`**: owns both textures, uploads the masks only when they change, and implements `ILookSwitchLayer`. `MapScene` makes it, hands it to `SceneLayers` for the switch, and offers one method for `MatchMap.Show` to call with the board. Build the table on first use: it took 10 to 45 ms in the trial. If it shows as a hitch, build it on the loading worker.
5. **`border_glow.gdshaderinc`**, included by `terrain.gdshader`:

   ```glsl
   // The strength of the glow at a place in the cell, from the nearest glowing edge.
   float border_glow_at(int number, vec2 uv) {
       int mask = int(texelFetch(glow_masks, ivec2(number, 0), 0).r * 255.0 + 0.5);
       if (glow_on < 0.5 || mask == 0) { return 0.0; }
       vec2 off = uv - texelFetch(cell_geometry, ivec2(number, 0), 0).xy;
       off.x -= wraps ? round(off.x) : 0.0;
       vec2 local = off * world_size;
       float best = 0.0;
       for (int i = 0; i < 6; i++) {
           if ((mask & (1 << i)) != 0) {
               vec4 edge = texelFetch(glow_edges, ivec2(number, i), 0);
               float t = clamp(1.0 - (edge.z - dot(edge.xy, local)) / (edge.z * GLOW_REACH), 0.0, 1.0);
               best = max(best, t * t);
           }
       }
       return best * GLOW_OPACITY;
   }
   ```

   `GLOW_REACH` is 0.85 of the way to the middle, and `GLOW_OPACITY` is 0.6. In `terrain.gdshader` the glow is the first layer of `mark`, under the border: its alpha is the result times `side.a`, and its color is `side.rgb`. The existing border line is then composited over it, as the dash is over the border. It is emission, so the light and the weather do not change the seat's color.
6. The map proof, the new-game preview and battles never set a mask, so they have no glow. **Trap:** a texture that was never set reads as white, which would mark every edge. Declare `glow_masks` with `filter_nearest, hint_default_black` and `glow_edges` with `filter_nearest`, and let `glow_on` start at 0. The includes that hold `cell_geometry`, `world_size` and `wraps` (`hex_marks.gdshaderinc`) come first.
7. **Settings row:** "Border glow", with a tip such as "Each side's color glows inward along the edges of its territory."

### Tests

- `CellEdgeTableTests` (use `MapFixture`, as `CellGeometryTableTests` does): every edge's line is at the same distance from both of its ends. Neighbors point at each other. Cells on both sides of the date line give small offsets on the global map. A pentagon has 5 edges, if the global map has one.
- `BorderGlowTests`: two hexes of one side do not glow between them. Two sides do, each on its own side. An unknown, an unclaimed and a Neutral neighbor count as different. Neutral itself does not glow. The missing edge of a pentagon never does.
- Pictures: the global map at `view=wide` and Western Europe at `view=middle`, and one of them with `palette=night`.

### Documents

The list above, and `map-surface.md` line 85: "The hex itself is never tinted" is no longer true. The same claim stands in the remarks of `CellLook` and of `MapBoard.LookOf`. Correct all three in this commit, and only in this one.

## Phase 14: Dimming of Explored Hexes Out of Sight

### What It Looks Like

An explored hex that the seat cannot see now is darker and grayer than one in sight. Unexplored hexes keep their pale dotted look.

| Who looks | What is dimmed |
|---|---|
| A player with fog of war on | Explored hexes out of the seat's sight |
| A player with fog off, or an observer of every side | Nothing |
| An observer with one side picked in View as | What that side cannot see |
| Turn Playback as a player | Explored hexes out of the seat's sight on the shown turn |
| Turn Playback as an observer, Playback of a finished match, and a recording of the Electron game | Nothing, because they show every side with no fog |
| A battle, the new-game preview and the map proof | Nothing |

### Work

1. `CellLook` gets `bool Dimmed`, false by default. `MapBoard.LookOf` sets it when the board has fog, the hex is explored and it is not visible. All three facts are in the board now (`_fog`, `_explored`, `_visible`). There are two `return` statements. Set it in both. Describe it on the new property and leave the remarks of `LookOf` alone, which the glow edits.
2. `CellLookTable.EncodeFlags` writes it into the alpha of the flags texture, which is a constant 255 today and is read by nothing: 255 for dimmed and 0 for not. Correct the comments, and the expected bytes in `CellLookTests`.
3. `MapInspection.Look` clears it while T is held, because T shows the terrain of hidden hexes as unexplored.
4. **`dimming.gdshaderinc`** with one function and one uniform for the switch:

   ```glsl
   vec3 dimmed_color(vec3 color, float amount) {
       float gray = dot(color, vec3(0.2126, 0.7152, 0.0722));
       return mix(color, mix(color, vec3(gray), 0.45) * 0.58, amount);
   }
   ```

   `terrain.gdshader` applies it after the weather, the snow and the dots, and just before the coastline. So lines, borders and marks keep their colors.
   - Set the switch uniform on every material that includes the file (the terrain, the four hint materials and the street grid), in every scene, and again when the row changes.
5. **Trees, blocks and rubble must be dimmed too.** In the first trial they were not, and bright cities stood on dark ground. The materials are `hint.gdshader` and `hint_lined.gdshaderinc`, which `hint_lined`, `hint_city` and `hint_rubble` include.
   - In `vertex()`, look up the cell under the instance's origin (`MODEL_MATRIX[3].xz`) in `cell_numbers`, as `hex_marks.gdshaderinc` does, then its alpha in `cell_flags`. Pass it on in a `varying flat float`.
   - In `fragment()`, change the albedo before the haze, the snow lines and the emission of cinders. Cinders keep glowing.
   - Give the four materials of `HintLayer` both textures once they exist, with `world_size` and `wraps`, which the lookup needs too. The flags texture object stays the same when it is updated (`CellLookLayer`), so set it once.
   - **Trap:** as in phase 13, a sampler that was never set reads as white, which here dims everything. Declare the flags sampler of the new include with `hint_default_black`.
   - `HintLayer.cs` has 482 lines. Put the lookup in an include of its own with its own uniform names.
6. The paved tint and lines of the street grid (`street_grid.gdshader`) take the same amount. `HexMarks` does not hold it, so read it from `cell_flags` at `marks.number`, after `hex_marks_at`, and set `ALBEDO` after that: dim first, then mix in the haze. Do not add a field to `HexMarks`, which every ground line shares.
7. Pieces, build panels, city lights, smoke, clouds, roads and names are not dimmed. The minimap does not change.
8. **Settings row:** "Out of sight dimming", with a tip such as "Explored hexes that you cannot see now are darker."

### Tests

- A new class, `DimmingTests`: visible, explored and unexplored hexes with fog on. Fog off. A null viewer. A viewer picked by an observer.
- `CellLookTests`: the alpha byte. `MapInspection` is in the Godot project and has no tests, so check T by hand, or leave it to **Try the Feature** and say so.
- `ReplayFrameBuilder`: a Playback step of a seat with fog dims from that step's own sightings. A step of every side, and a recording that was played with fog on, dim nothing.
- Pictures: a fogged match at `view=close` over a forest and a city that are out of sight, in the default and the Night palette, and with snow (a January turn).

### Documents

The list above, and in `map-surface.md` the section **Terrain and Exploration**, which has two states today and now has three. Add the state to the legend in `doc/how-to-play.md`. Check `doc/ux/resolution-playback.md` and `doc/ux/replay-panel.md` for sentences about how hexes look.

## Phase 15: Front Lines

### What It Looks Like

Where opposing units stand in neighboring hexes, the shared edge burns: a narrow, flickering band, yellow in the middle and deep red at its rim. It lies over the ground, the borders and the city blocks, and under the pieces, marks and names.

- Two hexes share a front line when a unit in one and a unit in the other have different owners. Neutral counts as an opponent.
- Only units that the view shows now count. A last-seen ghost makes no front line.
- Agreements between sides are ignored. They are not always known to the seat, and a front line that vanished would give one away.
- In a battle the same rule holds for sub-units.
- With Reduce motion on, the band stands still.

### Work

1. **`AgentWars.Presentation/Board/FrontLines.cs`**: a pure method that takes an `IUnitBoard` and returns the shared edges (`HexEdge`), each once and in a fixed order. `IUnitBoard.Piles` holds only units that show now. Check this for `MapBoard` and test it. Both boards implement the interface, so one method serves both maps.
2. **`AgentWars.Presentation/Surface/FrontLineStrips.cs`**: a pure method that turns the edges into the strips' vertices for each terrain column, so that it can be tested.
   - **Trap:** on the global map the two ends of an edge can lie on opposite sides of the world, and a strip between them would cross the whole map. Bring the second end to the first one's side, as `RouteLine.Unwrapped` does, then choose the column by the edge's middle (`TerrainColumns.IndexOf`) and take off its whole world widths (`TerrainColumns.WidthsFromHome`).
   - Use the first and last point of `HexGrid.EdgeBoundary`, which can hold a third one.
3. **`AgentWars.Godot/Terrain/FrontLineLayer.cs`** (`IGroundLayer`, `ILookSwitchLayer`), modeled on `StreetLayer.cs`: a flat mesh for each terrain column, in the column's node, so that the wrap of the global map works. Rebuild only when the set of edges changes. `MapScene` owns it, and `MatchMap.Show` and `BattleMap.Show` pass their board.
   - Each edge is a strip along the line between the edge's two ends, 16 pieces long and 4 wide. Its half width is 0.24 of the edge's length. UV holds the way along (0 to 8) and across (-1 to 1), and UV2.x the share of the way (0 to 1).
   - Build its bounds as `StreetLayer.WithHeights` does, or the strip vanishes at some angles. `Refresh` updates them after a change of the relief.
   - Make the material when the map is built and not at the first front line, and look for a hitch when the first one appears.
4. **`front_line.gdshader`**: unshaded, `depth_draw_never`, `shadows_disabled`. The vertex part is that of `street_grid.gdshader`, with a depth lift of 6 world units in place of 0.4, and with one difference. The street grid reads a height above the ground from `UV2.x`, but a front strip's `UV2.x` is the share of the way. Give the front strip a small constant height (a uniform) instead.
   - **Do not draw the front in the terrain shader.** The first trial did. City blocks hid most of it, and contested borders are often urban. The lifted overlay stays whole over blocks, and pieces still cover it, because they are drawn later.
   - Two moving layers of value noise shape the rim. The color goes from `(0.85, 0.07, 0.01)` at the rim to `(1.0, 0.72, 0.25)` in the middle. Both ends fade over 0.12 of the length. The haze takes at most 70 percent of its opacity.
   - Its clock is a uniform that the layer advances each frame, as `SmokeLayer.Follow` does with `smoke_clock`, and holds under Reduce motion. Do not use `TIME`, which the shader cannot stop.
   - Copy the surface with `GroundLineMaterials.CopySurface`, and register the material with `RegisterLineMaterial`.
5. **Draw priority.** It lies over roads and railways and under the city lights and clouds: `FrontLines = -20`, which the first commit of phase 13 left free.
6. The new-game preview, the title screen and the map proof show none.
7. **Settings row:** "Front lines", with a tip that says "Reduce motion" stops the flicker. `EffectRows.MotionNote` has the words.

### Tests

- `FrontLinesTests`: neighbors of two sides, of one side, and of a side and Neutral. A mixed pile. Two hexes apart. A ghost. An enemy that fog hides gives no edge. Each edge once. A battle board.
- `FrontLineStripsTests`: an edge across the date line of the global map gives a short strip in one column. Every strip is as long as its edge. A battle's surface works too.
- `MapDrawOrderTests`: over railways, under lights and pieces.
- Pictures:
  - The world map: `world-orders.sqlite` (`AGENT_WARS_SAMPLE_ORDERS`, see `AGENTS.md`) at `view=close` has one front edge, in a built-up area.
  - A battle: `two-humans-seen.sqlite` (`AGENT_WARS_SAMPLE_BATTLES`) with `ai-seats=2,3 docshot=tactical-road-movement` opens a battle with 9 front edges.

### Documents

The list above, and `doc/ux/tactical-battle-controls.md`. In `map-surface.md`, add it to the draw order, if that is listed.

## Phase 16: Seasonal Light

### What It Looks Like

The light takes a tint from the date: cool in January, fresh in April, bright and warm in July, amber in October, and in between on the days between. It is never dark. The sun keeps its angle, so shadows and the sea's glint stay where they are.

- **Both hemispheres.** The season is that of the latitude in the middle of the view. North of 15° N it is the northern one, south of 15° S the southern one, and in between they blend. So a player who pans the global map from Europe to Australia in January sees winter turn into summer. At the equator the light is close to neutral.
- A new turn, a Playback step or a recording's step changes the tint over about 2 seconds. With Reduce motion it changes at once. The first board sets it at once.
- A battle keeps the light of its world turn.
- The new-game preview, the title screen and the map proof keep today's light.

### Work

1. **`AgentWars.Presentation/Map/SeasonLight.cs`**, pure:
   - `YearShare(GameDate date)`: the place in the year from 0 to 1. A date with no day, as on the global map, counts as the middle of its month.
   - `At(double yearShare, double latitude)`: a tint for red, green and blue in linear light. It eases (smoothstep) between four anchors at the middle of January, April, July and October. The southern tint is the northern one half a year later. Blend the two by a smoothstep of the latitude from -15 to 15.

   | Anchor (north) | Red | Green | Blue |
   |---|---|---|---|
   | January | 0.90 | 0.97 | 1.10 |
   | April | 0.98 | 1.03 | 0.97 |
   | July | 1.06 | 1.02 | 0.92 |
   | October | 1.10 | 0.98 | 0.84 |

2. `MapBoard` gets `double YearShare`, from `GameCalendar.DateFor` with `LastTurnPlayed.Of(view)` and `Settings.Bonuses.StartMonth`, exactly as `TopBarModel.DateText` does, so that the light and the date in the top bar agree, also in a finished match, whose view is one turn ahead. `MapBoard.LooksLike` compares it too, and `BoardsLookAlikeOnlyWithoutAVisibleChange` gets a case for it.
3. `LookBands` gets `SetSeason(double yearShare)`, which `MatchMap.Show` calls. Its `Update` works out the tint from the pose's target (`SurfaceFrame.LatLngAtWorld`), fades toward it by engine time, and calls `MapLighting` only when a channel moved by more than 0.002. Without a `SetSeason` call, or with the effect off, the tint is 1, 1, 1. `Repaint`, which also runs when a Settings row changes, forgets the tint last applied, so that the next `Update` applies it again.
4. `MapLighting.Tint(lights, tint)` multiplies three things in linear light: the sun's color, the ambient color and the background (the unexplored sea around the map, `MapLight.LitOnFlatGround`). All three, or a seam shows at the edge of the map. A channel can pass 1. Only then, divide the color by its largest channel and multiply the energy by it, so that a tint of 1, 1, 1 gives today's numbers exactly.
   - `Repaint` sets the lights anew after a change of palette. Apply the tint again after it.
5. A battle uses the same `LookBands` (`BattleOpener` passes the world map's), so a battle opened in play keeps the season that the world map set. A match that is loaded in the middle of a battle holds its world view until the battle closes, so `MatchMap.Show` has not run. So `BattleWiring.ShowView`, which has the world view (`BattleWorld.View`), calls `SetSeason` too, with the same date as `MapBoard`. Put the step from a view to a year share in `SeasonLight`, so that both use it. Check both cases.
6. Pieces are lit, so their colors shift a little with the season. The trial's pictures of January, July and October looked right. The seat colors on the ground are emission and do not change.
7. **Settings row:** "Seasonal light", with a tip that names Reduce motion.

### Tests

- `SeasonLightTests`: each anchor. Continuity across December and January, in steps of one day. South in January equals north in July. The equator is between them. For every day and latitude, each channel stays from 0.80 to 1.15, and the brightness of white (0.2126, 0.7152, 0.0722) stays within 5 percent of 1.
- A new class, `SeasonBoardTests`: the year share of a board on the global map and on a region, with a start month other than January.
- `MapLight`'s existing tests pass unchanged.
- Pictures: one view in January, April, July and October. The global map moves one month each turn, and a console match with `--turns N` stops at turn N + 1, so matches with `--turns 12`, `3`, `6` and `9` give them. Look at `look=` a cell in Australia and one in Europe in the same file. Try the Night and Classic palettes.

### Documents

The list above. In `architecture-v1.md` it is under **Lighting**. In `how-to-play.md`, say that the light is only a look and changes no rule, because the game has weather with rules of its own.

## Phase 17: Miniature-Look Blur

### What It Looks Like

When the camera is tilted, the ground at the top and the bottom of the view is out of focus, like a photo of a model. The middle is sharp. When the camera looks down, there is no blur.

- **Threshold.** The blur is off at a tilt of 70° or more (90° looks straight down), full at 60° or less, and eases in between. The camera's fullest tilt is 55° (`CameraPose.TiltAt`), so it is full from a little before full tilt.
- What stays sharp everywhere: pieces and their counts, build panels, names, roads, border lines between countries, order lines, marks, and the whole interface. They are drawn after the blur. What blurs: the ground, water, trees, blocks, streets, hex edges, territory borders and the glow, and with them the home dashes and the selection ring of a hex, which the terrain's shader draws.
- The global map's widest view and a battle's opening view look down, so they have none.
- The blur does not move, so Reduce motion changes nothing.

### Work

1. **`AgentWars.Presentation/Map/MiniatureLook.cs`**: `Strength(double tiltDegrees)`, and the constants of the bands and the radius.
2. **`AgentWars.Godot/Terrain/MiniatureBlur.cs`** and **`miniature_blur.gdshader`**: one quad over the whole view, built as `HeatShimmer.cs` is. Do not use the engine's depth of field (`CameraAttributes`): it follows the depth and not the screen, and it also blurs pieces and names.
   - Bands: the top 34 percent and the bottom 30 percent of the view, each easing from 0 at its inner edge to 1 at the edge of the screen. Discard pixels under 0.02, so the middle costs nothing.
   - 16 samples on a golden-angle spiral. The largest radius is 0.0055 of the view's height.
   - **Trap:** pieces write their depth before the picture that the shader reads is taken, so that picture has holes where they stand. Leave out each sample that is nearer to the camera than the pixel itself (its depth value is more than 1.03 times the pixel's own, because Godot's depth is reversed). Without this, dark rings show around pieces.
   - Keep the samples inside the screen, or the edge smears.
3. Its draw priority is above the street grid and below every line, so that the streets blur with their ground: `MiniatureBlur = -27`, which the first commit of phase 13 left free. Hot ground inside a band loses its wobble there, which is accepted.
4. `MapScene` makes it, and `MapScene.Follow` gives it the pose's tilt, so it works on the world map, in battles, in a recording and in the map proof. The node starts hidden. The new-game preview and the title screen never call `Follow`, so it stays hidden there. Hide the node when the strength is 0, so it costs nothing.
5. **Settings row:** "Miniature look", with a tip such as "Blurs the ground at the top and bottom of a tilted view."

### Tests

- `MiniatureLookTests`: 0 at 90 and at 70, 1 at 60 and at 55, rising in between. At the distances of `CameraPose`, the widest global view gives 0 and a regional close view gives 1.
- `MapDrawOrderTests`: between the streets and the state borders. The shimmer is still the lowest (`TheWeatherLiesInItsPlaces`).
- Pictures: Western Europe at `view=close` and `view=middle`, the global map at `view=wide` (no blur) and `view=close`. Zoom in on pieces, counts and names inside the bands: they are sharp and have no ring around them.

### Documents

The list above, and the section **Camera** of `map-surface.md`.

## Phase 18: All Five Together

This phase's own commit holds only documents and small fixes. If an effect needs a fix, put the fix in a commit of its own that names the effect, so that the pair can be reverted together.

1. **Measure all five together** against `effects-off=glow,dimming,frontlines,season,miniature`, as **Measuring Each Effect** says. Add the table to `doc/architecture-v1.md`, **Measured Frame Times**, with the date, Godot 4.8, what else ran on the machine, and the relaxed target and its reason. Ask the user if a limit is passed.
2. **Prove that each can be reverted.** In a scratch clone, for each of the five effect commits in turn, and not for the one that made room: `git revert --no-commit <commit>`, build, run the tests of the effects, then reset. Code must revert with no conflict. A conflict in a one-line list of a document is fine. Report it.
3. **Look at them together,** in one picture for each palette (seven), at `view=middle` in a fogged match. A dimmed hex, a glowing border and unexplored land must be easy to tell apart in each. Look also at rain, snow and heat.
4. **Check the switches:** each `effects-off=` name alone, and all of them. With all off, a picture of a January turn must match one from before phase 13 (made from commit `080d40ae` in a scratch clone), except for moving parts.
5. **Last check of the documents.** Search `doc/`, `README.md`, `AGENTS.md` and the code comments for: `never tinted`, `MAP EFFECTS`, `effects-off`, `fifteen`, `sixteen`, `16.7`, and the draw priorities that moved. Add the effects to **The Project** in `AGENTS.md`, in one sentence.

## Left for the Later Stages

### Final Review and Full Tests

- `dotnet test` on the whole solution, with the `TwoProcess` tests, and the Python tests that the pull request checks run.
- The Godot load check on 4.8, with `$env:GODOT_PATH` set as phase 1 says: build, `--import`, then `python tools/check_scene.py`.
- An export of each platform with the 4.8 templates: `python -m tools.export_client --clean --maps global,western_europe`, and `--platform linux` and `--platform macos` with `--maps none`. These need the real `%APPDATA%`, because the templates are there. Give each `--output` a new folder in the run's scratch folder. The default, `dist/<platform>`, may hold a test build that the user is playing, and `--clean` would remove it.
- Compare each failure with `doc/known-test-failures.md`.
- Review with these questions: Does any path drop damage when nothing was destroyed? Can a watcher learn of damage in a hidden cell? Is any random draw added, removed or moved with the option off? Can a map effect show a player something that the view does not hold, such as a front line at a hidden unit or a glow at a border the seat does not know? Does each effect stop its cost when it is switched off?

### Try the Feature

Use a scratch `APPDATA` and `LOCALAPPDATA`, and scratch folders for `matches=`, `--matches` and `--logs`. Set no model key. Stop only the programs you started.

1. **Popup size.** Record the first frames after a loss popup and after a commanders' message, each with short and long text. The height must not shrink. Repeat after a change of the window's size and with a tab change in the message window.
2. **World map.** As a player and as an observer, play turns until both sides have damage. Check the sides, the Reports tab and that hidden enemy units are not named. Then press P as each: an observer's turn steps show every side, also with one side picked in View as, a player's show only their own, and the Reports tab gains nothing.
3. **Battle as a player.** Open a sample battle (`AGENT_WARS_SAMPLE_BATTLES`, see `AGENTS.md`), fight some beats, and check the popup, cracks, callout marks, tips and odds. Then exit and compare each unit's strength with the table.
4. **Battle as an observer.** Use `observe=on ai-only-battles=balanced` and check a popup for each beat with losses, under side names.
5. **Watcher.** In a match with three human seats, let the third watch. It gets popups only for what it sees.
6. **Save and load.** Save in the middle of a battle with damaged sub-units, load it, and replay the beats. The damage must be the same. Load a file from before this work that was saved mid-battle too.
7. **Option off.** Fight one battle with Step losses off. Nothing new shows, and one hit destroys.
8. **Length.** Note how many beats AI-only battles take and how they end. The beat limits and the three quiet beats stay as they are by the owner's choice, so report the numbers and change nothing.
9. **Godot 4.8.** Start, play and close the client several times, in the window and as the exported program. Note any run that does not end within a minute of closing. Compare heat, rain and an opening view with 4.7.2 pictures, with the five map effects off, and check that popups and tips sit where they should. Check that `Alt+Enter` does not change the window mode, hold a press on a disabled button while it becomes enabled, and move the mouse while typing in the chat. Run `measure=` on both versions if a view feels slower.
10. **The handle error.** Search the logs of the runs above for "Handle is not initialized". Make no extra runs for it. If it shows, report it with its stack, because a place was missed. Its absence proves little.
11. **Screens after the resource change.** Compare the title screen, the splash, the new-game screen, the console's tabs, the chat, the tips, the minimap and a battle with the build before this work, and look at the map's city lights, smoke, sparks, sight lines and units close up. Nothing may differ except what this plan changes. Compare with `effects-off=glow,dimming,frontlines,season,miniature`.
12. **Map effects as a player with fog.** Play some turns on the global map and on Western Europe. Move a unit away and see its old surroundings dim. Bring units next to an enemy and see the front line appear, and leave when they part. No front line may point at an enemy that is not shown. Hold T, and switch the Control layer off.
13. **Map effects for others.** An observer of every side (no dimming), one with a side picked in View as, turn Playback with P, as a player and as an observer, and a recording of the Electron game (`AGENT_WARS_SAMPLE_RECORDINGS`). In each, the front lines and the season follow the turn that is shown. Only a player's Playback and a picked side dim: an observer's Playback and a recording show every side with no fog, so nothing in them is dimmed.
14. **Battle.** The opening view looks down and has no blur. Zoom in: it fades in with the tilt. Front lines follow the sub-units after each beat, and there is no glow or dimming. A match loaded in the middle of a battle has its season's light at once.
15. **Seasons.** Step through a year on the global map with Playback, over Europe and over Australia. The change is gradual, and nothing is hard to read in any month.
16. **Reading the map.** In every palette, and with the blur full: unit counts, names, build panels, seat colors and the selected hex. Tilt and zoom slowly through the threshold, and look for a jump.
17. **Switches and Reduce motion.** Each row of MAP EFFECTS applies at once and is remembered after a restart. All rows can be reached at the smallest window. A settings file from before this work has all five on. Reduce motion stops the flicker and makes the season change at once.
18. **Frame times.** Repeat the measurement of all five with as little else running as possible, and ask the user first if programs of theirs would have to close. The target is in **Measuring Each Effect**. Pan and zoom by hand, and look for stutter when a turn arrives.

### Pictures

Decide this before the final review, so that new pictures are in the branch before the numbers are counted. Pictures of battles in the README and guide (`python -m tools.doc_shots`) may need a new take if they show loss popups or damaged units. Decide after the try-out.

The map effects change every picture that shows a match's map, so take all of those again with the effects on, once the user has seen them. The documentation update takes them. It asks first whether the user has seen the effects, and waits for the answer. `python -m tools.doc_shots --list` names the pictures. Compare each with the old one: a sentence near it in the README or guide may describe colors or marks that look different now. If the picture of the README's top shows no front line or glow, consider another turn of the match.

### Commit, Push, and Open the Pull Request: Time and Token Numbers

This stage counts the numbers once, as its last content change: after the final review and its fixes, and before the pull request is opened. **They are not made again after that, also not when the pull request gets a number or is merged** (the user's decision). Skip this section only if the upgrade was taken out.

**Privacy.** Transcripts are read in place. Pull request data goes to the scratch folder. Never commit, quote or print either, and put no transcript folder path in a commit, a document or the pull request.

1. **Commit everything else first**, so the branch's commit times are complete.
2. **Add the category rows** below to `doc/data/effort-categories.csv`. They cover each branch merged since the last count and this one. Then compare with `gh pr list --state merged`: a branch merged since December 31, 2026 needs a row too. An unmerged branch of another session needs `--leave-out <branch>`. The tool stops with the branch's name when one is missing.

   ```csv
   docs/effort-weather-network-pictures,,Guide rewrite,Guide and README revision,Release,Packaging
   prompt/production-answer,,Production prompt,Production answer prompt,Fixes and cleanup,AI and messages
   ux/ready-clock-minutes,,Ready clock,Ready clock minutes,Fixes and cleanup,Interface
   docs/release-prep,,Release prep,Release preparation,Release,Packaging
   ux/battle-weather-icon,,Weather icon,Battle weather icon,Fixes and cleanup,Interface
   feature/schema-and-fortification-updates,,Fortifications,Schema and fortifications,Fixes and cleanup,Core rules
   feature/step-losses-and-attrition-1,,Step losses,Step losses and attrition,Fixes and cleanup,Core rules
   feature/unit-upgrades-1,,Unit upgrades,Unit upgrades,Fixes and cleanup,Core rules
   feature/agent-run-releases-1,,Agent releases,Agent-run releases,Release,Packaging
   feature/ux-fixes-and-battle-damage,,Godot 4.8,Godot 4.8 upgrade,Godot 4.8 upgrade,Foundation
   ```

3. **Count and draw**, in PowerShell from the repository root. `$scratch` is the run's scratch folder. `$t` is the folder `.claude/projects` in the user's home. The three transcript folders are the ones of this repository, of its `-map` worktree and of the reference clone.

   ```powershell
   $branch = 'feature/ux-fixes-and-battle-damage'
   git fetch origin main
   $numbers = gh pr list --state merged --limit 500 --json number --jq '.[].number'
   $prs = @(foreach ($n in $numbers) { gh pr view $n --json number,title,headRefName,mergedAt,commits | ConvertFrom-Json })
   $commits = @(git log --format=%aI origin/main..HEAD | ForEach-Object { [pscustomobject]@{ authoredDate = $_ } })
   $stop = (Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ', [Globalization.CultureInfo]::InvariantCulture)
   $prs += [pscustomobject]@{ number = $null; title = ''; headRefName = $branch; mergedAt = $stop; commits = $commits }
   ConvertTo-Json -InputObject $prs -Depth 6 | Out-File -Encoding utf8 "$scratch/prs.json"
   python -m tools.effort_stats --prs "$scratch/prs.json" --transcripts "$t/F--Projects-Personal-agent-wars-godot" --transcripts "$t/F--Projects-Personal-agent-wars-godot-map" --reference-transcripts "$t/F--Projects-Personal-agent-wars-public" --categories doc/data/effort-categories.csv --first-commit 2026-12-12T00:27:55Z --output doc/data
   python -m tools.doc_charts --data doc/data --output doc/media
   ```

   If matplotlib is missing, install it as `AGENTS.md` says. A trial on December 31, 2026 took a few minutes, most of it for the `gh` calls, and gave 78 rows and 12.54 billion tokens. The rows of earlier milestones should come out as committed. A few more calls are normal for a branch whose session went on after its merge or after the last count. Look into any other change before you go on.

4. **Update `README.md`, Time and Tokens**, from the new CSV files:
   - The paragraph of totals: calls, tokens, the share of cache reads, cache writes, output, and the tokens of each model. Opus 5.6 is new there.
   - Active and calendar hours. "To the last merge" becomes the moment where the count stops.
   - "Up to three ran at once" and the summed hours. Check the first against `effort-activity.csv`.
   - The stage table, with a new row "Godot 4.8 upgrade" and new milestone counts, and the domain table, where this branch counts under Foundation. Each share is of the total that includes the unattributed calls, as now.
   - The table of the largest milestones, and the paragraph just above **Time and Tokens**, which says which milestones took the most.
   - One plain sentence after the stage table, such as: `The Godot 4.8 upgrade row covers everything built on that branch, which also has the popup fixes, the damage to battle sub-units and five new map effects, and the count stops at <local date and time>, just before its pull request was opened.`
5. **Check.**
   - `python -m unittest tools.tests.test_effort_stats tools.tests.test_doc_charts tools.tests.test_doc_media`, and `dotnet test AgentWars.Guardrails.Tests`.
   - Look at all five charts: every label and legend row is inside the picture, and the new stage and row are there.
   - `git diff` of `doc/data` holds only labels, branch names, numbers and times.
   - Add up the README's tables and compare them with `effort-summary.csv`.
6. Commit the CSV files, the charts and the README together, then push and open the pull request.

### After the Merge

The coordinating session switches the user variable `GODOT_PATH` to 4.8, with the commands and the way back in phase 1.
