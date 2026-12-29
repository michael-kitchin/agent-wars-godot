# Execution Plan: Required Answer Lists, Fortification Walls, and Scrambled City Blocks

This plan builds three things on the branch `feature/schema-and-fortification-updates`:

1. **The middle path for the answer schema.** The AI's answer schema requires `airStrikes`, `ferryOrders`, `airDrops`, `missileLaunches` and `agreementDecisions` whenever it offers them, as it already requires `productionOrders`. The prompt teaches each with an "Always send …, as [] only when …" sentence. `holdAutomaticFireAgainst`, `operations`, `memoryUpdates` and `callbacks` stay optional.
2. **Fortification walls.** Everything in [2026-12-29-fortification-walls-visual-spec.md](2026-12-29-fortification-walls-visual-spec.md) ("the walls spec"), with its pictures in `2026-12-29-fortification-walls-media/`. Lit 3D walls replace the flat ticks on the world map and in battles, and the legend chip and the fortification token picture change to match.
3. **City blocks and rubble.**
   - Rubble takes its cell's density level.
   - Block heights fall in separate bands per level, from one table of shares that both maps read.
   - Blocks and rubble move among fixed slots inside their cells and turn, both chosen by an H3-ID hash.
   - No two blocks overlap. Where cells sit too close for full-size blocks, the blocks and heaps there are narrowed.
   - No block, heap or city rubble disk sits on any water, lakes included.
   - Rubble heaps and lost-city disks are drawn 25% lighter.
   - Heaps vary in shape.

Read the decisions log first: [2026-12-29-feature-schema-and-fortification-updates-decisions.md](2026-12-29-feature-schema-and-fortification-updates-decisions.md).

- Its **User** rows bind you, and a later User row overrides an earlier one. For example, the battle's block heights follow the row on equal proportions, which replaced an earlier answer.
- The **Agent** rows are the planner's calls, and the phases follow them.
- When you make a call of your own, add a row as your run's prompt says.

**Leave the walls spec and its media folder where they are.** Don't stage, move or edit them. The run that opens the pull request archives them with this plan and the decisions log.

Each phase ends at a state that builds, passes its targeted tests, updates its documents and can be committed on its own. Commit only when your run's prompt allows it (rule 11).

| Phase | What it delivers | Needs |
|---|---|---|
| 1 | The schema requires the five lists when it offers them | None |
| 2 | The prompt teaches the five lists with "Always send" sentences, in strategic and battle prompts | 1 |
| 3 | No block, heap or city rubble disk on any water: a stricter coast test, and water-terrain cells | None |
| 4 | Rubble takes its cell's level, block heights fall in separate bands, and rubble is lighter | 3 |
| 5 | Blocks and heaps move among thirteen fixed slots and turn, by hash, with no two blocks overlapping | 4 |
| 6 | Heaps of rubble vary in shape, by hash | 5 |
| 7 | The wall geometry in Presentation, with tests (nothing drawn yet) | None |
| 8 | Walls on the world map and in battles, replacing the ticks | 7 |
| 9 | The legend chip and the token picture show a wall, and the tick code is gone | 8 |

Phases 1 and 2 touch only `AgentWars.Core` and its tests. Phases 3 to 6 change the city blocks one rule at a time, so a failing test points at one rule. Phase 7 puts every wall number and shape in Presentation before any client code uses them.

## Before You Start

### Read These

1. `AGENTS.md` and every rule in `.cursor/rules/`. These matter most here:
   - **01, 04:** orienting comments. Every new type and member gets Purpose, When to use, Expected outcome and Exceptions, as the code around it does. A shader file or include that you edit keeps its three-line header.
   - **06:** one copy of shared code:
     - One function gives the wall shape to the map, the battle, the legend chip and the token picture.
     - One water test (`HintPlacement.IsDry`) keeps every model off water, and one wet-cell test (`InfraMarks.IsWet`) keeps the rubble disks off it.
     - One slot rule places a block and the heap that replaces it.
     - One table of band shares sets block heights on both maps.
     - One color (`MapColors.Rubble`) paints the heaps and the disks.
   - **09:** a file should stay at or under 600 lines and must never pass 1000. Count before you edit.
     - `AgentWars.Godot/Play/MatchMap.cs` is at **600**: change its lines in place and add none. If a change needs more lines, move code out first.
     - `InfraLayer.cs` is at 565, `BattleMap.cs` at 556 and `HintLayer.cs` at 446.
   - **10:** at most 6 parameters. A positional record's parameters count.
   - **11:** no commits unless your run's prompt allows them.
   - **12:** no plan labels (phase numbers, run numbers, decision numbers) in code, `doc/`, the decisions log or commit messages.
   - **13, 14** and `doc/naming-conventions.md`, **16** for Markdown, **17** for Godot C#.
2. The design rules in `doc/architecture-v1.md`. The Godot project holds no rules. Every number and shape that can live in `AgentWars.Presentation` lives there, with tests.
3. `doc/ux-specification.md`, The Interface Matches the Reference. These are deliberate differences from the reference: the walls, the stricter water test, the slots, the narrowed blocks, the lighter rubble and the heap shapes. Each goes under Known Deviations in `doc/ux/map-surface.md`, with its reason.
4. Before Phase 7, the whole walls spec and every picture in its media folder. The text wins over a picture.
   - In `reference/three-js-fortification-study.js`, read the "Bastions, then walls" block and the functions `wallRun` and `outline`. Ignore "Fill-in segments" and "Stacked courses".
   - Port its numbers and shapes, not its structure.
   - The User rows confirm all eight of the spec's "Assumptions To Confirm" as written.
5. The documents each phase names. Each phase updates the documents it makes wrong, in the same change.

### Checks in Every Phase

Run from the repository root in PowerShell, starting with the line that reads `GODOT_PATH`:

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
dotnet build
```

`dotnet build` must report **no warnings**. Then run only the targeted tests that each phase names, with `--filter`. Don't run a whole suite, and don't start a match.

**"The Godot checks"** in a phase below means only this: `dotnet build` compiles `AgentWars.Godot` with no warnings. Don't run the Godot import or `python tools/check_scene.py` in a phase. `AGENTS.md` puts the load check in the full-test stage when a skill splits the work into stages, and the testing policy keeps smoke checks out of the implementation phases. The "Final review and full tests" stage runs these:

```powershell
& $env:GODOT_PATH --headless --path AgentWars.Godot --import
git checkout -- AgentWars.Godot/Assets
python tools/check_scene.py
```

Godot exits with 0 even when a script fails, so that stage reads what `check_scene.py` prints. A shader error shows only when the shader draws, so the "Try the feature" stage looks at pictures. A phase that edits a shader or a shader include says in its report that the shader is not checked yet.

Tests that last:

- No short time limits, no fixed waits and no fixed ports.
- No reliance on the order tests run in.
- Map tests share the `MapFixture` collection (`LoadedMapsGroup`). Join it rather than loading a map yourself.

### What the Planner Found

#### The Schema and the Prompt

- `AnswerSchema.ResponseFormat` (`AgentWars.Core/Prompts/AnswerSchema.cs`) builds `required` from `strategy`, `propaganda` and `orders`. It then adds `exitBattle`, `posture` and `productionOrders` when each is in `EnvelopeContract.Fields(gates)`.
- `EnvelopeContract.Fields` offers `airStrikes`, `ferryOrders` and `airDrops` whenever the seat has an air unit, **in battles too**. It offers `missileLaunches` and `agreementDecisions` only outside battles.
- An empty list is a no-op in every reader:
  - `ReplyReader.ReadEnvelope` expands `[]` into no rows for the air and missile lists.
  - `AgreementDecisionRows.Read` gives no decisions and no drop reason for a present `[]`.
- The texts that teach these lists:
  - `AnswerFormatText.Contract` holds "Optional top-level air actions: …" and "Optional top-level missile launches: …". The battle prompt uses the same method (`BattleSystemPrompt.cs`).
  - `DiplomacyRuleText.DecisionsParagraph` holds "Optional "agreementDecisions": … Omit the array to record nothing."
- `ProductionSubmitText.Clause` already ends with "Always send "productionOrders", as [] only when no queue should change.", in every prompt with production on. Production needs no change. Its wording is the pattern the new sentences follow.
- `AnswerFormatText.Example` shows the three air lists as `[]` and `missileLaunches` with a row. It never shows `posture` or `agreementDecisions`. `EnvelopeContract.RepairSchemaText` already shows every offered list.
- How the parity tests compare prompts:
  - Strategic and talk prompts go through `ElectronPrompt.Message` and `ElectronPrompt.Section` (`AgentWars.Core.Tests/Support/FortificationsSection.cs`). Both call `CorrectedPrompt.Translate`, which applies the fixed `CorrectedPrompt.Phrases`.
  - **Battle prompts are compared without that translation**, in `ExportedBattleSystemPromptTests` and `ExportedBattlePromptTests` (`AgentWars.Core.Tests/Battles/Briefing/`).
  - The reference's exported text holds "Optional top-level air actions" in `ai-rules`, `battle-ai`, `battle-match` and `talk-rules`. It holds the agreement paragraph in `battle-match` and `talk-rules`.
  - `AnswerFormatTests.EveryExportedResponseFormatIsTheReferences` compares 56 exported response formats through `WithProductionRequired`.
- `doc/parity-gate.md`, Corrected Rules, entry 19, records the `productionOrders` change. This branch adds entry 20.

#### Fortification Ticks Today

- The level and the color:
  - `FortificationTicks.PerEdge` gives the level, 1 to 4, from the fortified count and the hex's intact city cells.
  - `MapBoard` stores the level in `HexMarks.TicksPerEdge`.
  - `HexMarks.TickColor` is the controller's map color, the `MapBoard.UnknownOwner` gray, or Neutral's color.
  - Use both as they are.
- `MapBoard` gives marks only for explored hexes.
- `BattleGround.Ticks(view)` gives each fortified battle cell level 4 (`FortificationTicks.MaxPerEdge`), in the fortifying side's color.
- `MarkLayer` (`AgentWars.Godot/Terrain/MarkLayer.cs`) draws the ticks:
  - It builds one unshaded mesh per terrain column, through `Show(MapBoard)`, `Show(IReadOnlyList<HexMarks>)` and `Refresh(DrawnGround)`.
  - It rebuilds only the columns whose rows changed.
  - `MatchMap` makes one and calls `Show(board)`.
  - `BattleMap` makes one and calls `Show(_held ? [] : BattleGround.Ticks(view))`, so holding T hides a battle's ticks.
- Ticks hide in only two places: unexplored hexes, and a battle while T is held.
- `FortificationTicks.Edges` finds the real corners of a cell's projected ring.
  - The caller passes `Math.Min(ring.Length, 6)` corners today.
  - That is wrong for a pentagon whose ring holds more than five points.
  - Tell a pentagon with `HexGrid.Pentagons(resolution)`.
- Other users of ticks:
  - `LegendChip` draws `FortificationTicks.Segments` on the Fortified chip (`LegendRow.Ticks`).
  - `TokenDocShots.AddFortification` draws `doc/media/token-fortification.png` with ticks.
  - `LegendHatch.Lines` returns `TickSegment` values for the rubble crosshatch, which has nothing to do with fortifications.
- Sizes:
  - The piece radius `R` is `PieceGeometry.Radius`, 2.0 world units. Pieces hover `PieceGeometry.Lift` (3.2 units) above the ground.
  - A strategic hex spans `MapScale.CellSpanUnits`, 10 units, and a battle cell is drawn at the same span.
  - Check in `TokenLayer` and in the battle scene that battle pieces use `PieceGeometry.Radius` unscaled. If they don't, use the battle's own radius, as the spec says.
- Models:
  - Pieces and build panels use `ModelPaint.Make(WeatherUniforms?)` with `model_paint.gdshader`.
  - They take the wet and snow looks through `model_weather.gdshaderinc`, which puts snow on faces that point up.
  - They draw in the transparent pass in `MapDrawOrder` priority, after the cloud sheets. That is how panels draw "as if the cloud were not there".
- `DrawnGround.HeightAt(x, z)` gives the drawn surface, water included, so a wall that follows it crosses water at the water's surface.

#### City Blocks and Rubble Today

- **Spots.**
  - `UrbanSpots.Prepare` (`AgentWars.Presentation/Board/UrbanSpots.cs`) lists each hex's urban tactical cells in cell order, without airports and seaports.
  - Each cell has a spot at its center from `HintPlacement.ForCell`. The spot is null for a named cell, for a cell inside the coin's free circle, and for a wet cell.
  - `Standing(hex, lost)` skips the first `lost` entries. `Fallen(hex, lost)` takes them as rubble, at `RubbleHeightShare` of the block's scale. Each returns at most 24 spots.
  - `FallenCells` names the cells whose rubble disk `InfraMarks.WithoutPieces` leaves out.
- **Levels.**
  - `TerrainLevels.OfUrban(map)` counts every **start** urban tactical cell of the map, from the pack data, once. So a level never changes during a match.
  - A cell that lost its city is still urban in the pack data. So **today's count already treats urban and rubble neighbors alike**.
  - The battle reads the same levels (`BattleGround.UrbanSpots(..., levels)`).
  - What is missing is that rubble ignores its level: `HintKinds.StepOf(Rubble, _)` is 1, 1, 1.
- **World blocks.**
  - Height is `SizeOf(Block)` (0.25 to 0.5, from the hash) times `StepOf(Block, level).HeightShare` (0.8, 1.5 or 2.4). So the levels overlap: Low 0.20 to 0.40, Medium 0.375 to 0.75, High 0.60 to 1.20.
  - Width is `BlockWidth` (0.28) times 0.85, 1.0 or 1.2.
- **Battle blocks.**
  - `BattleCityCluster.Of` places six blocks per cell on two rings (1.9 and 2.7 units), at angles `spot.Yaw + index * 60°`. The ring is already turned by the cell's hash, because `spot.Yaw` is `Unit($"{cell}:Block", 0, 2)` from `HintPlacement.ForCell`.
  - A battle spot comes from `UrbanSpots.Spot`, which is `ForCell` on the cell's center: when the center fails the water test, the whole cluster goes.
  - A lost airport or seaport is not a port in the battle's view: `InfrastructureDamage.Destroy` clears the lost feature in `state.Rubble`, and `BattleViews` reads the current features, so its `BattleCellView` has `Rubble` true and `Airport` or `Seaport` false. Only the map's start data (`GameMap.TacticalCells`) still says it was a port.
  - Their heights are the fixed factors `[1.0, 0.65, 0.85, 0.5, 0.95, 0.7]`, times `BattleBlockStep` (0.65, 0.95, 1.15), times `BattleBlockScale` (about 4.29).
  - In world units that is about Low 0.35 to 1.39, Medium 0.51 to 2.04 and High 0.62 to 2.46.
  - Their widths are 1.02, 1.2 or 1.44 units.
- **Water.**
  - `HintPlacement.IsDry` tests the model's middle and eight outline points against `MapSurface.WaterAt`, with one texel of margin. A texel is water at 128 of 255 or more (`WaterLimit`).
  - The water share comes from the elevation pack's water mask. The basemap pipeline builds that mask from Natural Earth **sea and lakes** alike (`tools/basemap_pipeline/elevation_pack.py`).
  - The world surface (`MapLoader`) and the battle surface (`BattleSurface`) both read that mask, at the strategic and the battle zoom. So the test already covers lakes in both places.
  - Three gaps remain:
    1. Coast texels under half water count as dry, although the terrain blends water into them.
    2. A battle paints a tactical cell whose terrain is `TerrainKind.Water` in the water color (`BattleGround.Look`), even where the mask says land. A block or heap can stand on such a cell today.
    3. The flat rubble disk (`InfraMarks`, drawn by `InfraLayer`) is never tested against water. It lies on exactly the cells whose heap was refused for water, and on every lost cell while the Urban blocks and rubble effect is off.
  - With `effects-off=blocks`, `MapLoader` sets `SceneContent.Urban` to null and no `UrbanSpots` exists, yet the disks show on every lost cell. So the disks' water rule must not depend on `UrbanSpots`.
- **Spacing.** Measured on all 24 maps while this plan was reviewed, with a throwaway program that left water out.
  - Tactical cell centers are not one distance apart. A regional map's frame scales by the cosine of its middle latitude, so cells toward the equator come out smaller. The nearest neighbor is about 0.42 world units away at the least on `western_europe`, 0.33 on `northern_europe` and 0.28 on `eastern_europe`.
  - A block is 0.24, 0.28 or 0.34 units wide at Low, Medium and High. So some blocks overlap today: 325 adjacent pairs on `western_europe` alone, by their turns.
  - A circle round a block is too coarse a test: a High block's circle needs 0.48 units, more than most cells of `western_europe` have. The test must use the blocks' real square outlines.
  - Turns and slots alone leave overlaps on `northern_europe`, `eastern_europe` and `eastern_asia`. With a block's width also capped at **0.76 of the distance to its nearest neighboring cell** (the owner's decision), and each center square turned to line up with the cell lattice, no two center squares overlap on any of the 24 maps. That is the fallback that guarantees Phase 5.
  - With that cap, the narrowest blocks are 0.74 of full width on `eastern_europe`, 0.76 on `northern_europe`, 0.88 on `eastern_asia`, 0.89 on `northern_america`, 0.90 on `west_africa_coast`, 0.93 on `caribbean` and 0.96 on `western_europe`. The other 17 maps are unchanged.
  - A slot at a quarter of the inradius nearly always clears a neighbor that stands at its center, so Low and Medium areas scramble visibly. In the trial more than half of the blocks of a dense map left their centers.
  - Battle clusters don't need the cap: their six blocks stand at least 2.40 units apart and the widest pair needs 2.04.
  - On a wrapping map (the global map), a cell's boundary, its neighbors and an offset slot can cross the 180th meridian in world X, as `MarkLayer.Aligned` handles for the ticks.
- **Color.**
  - The "lost city dots" are the flat rubble disks: `InfraMark`s of kind `InfraKind.Rubble`, drawn by `InfraLayer` at the close view and in battles.
  - The disks and the heaps share one color, `MapColors.Rubble` (`#6B4533`, in `AgentWars.Presentation/Map/MapColors.cs`). `InfraLayer` reads it for the disks, and `MapPalette.HintOf(Rubble)` returns it for the heaps on every palette.
  - The reference marks a lost cell with a translucent hatched fill (`rubbleOverlayFill`, `terrainHexPalettes.ts`), not a brown disk. So the color is the port's own, and the disk and heap already have a Known Deviation in `doc/ux/map-surface.md`.
  - The legend's Rubble chip and the tooltip swatch use the hatch and the urban chip color, not `MapColors.Rubble`, so they stay.
- **The heap mesh.**
  - `HintMeshData.Of(HintKind.Rubble)` builds one fixed heap: eight tilted boxes from the `Rubble` table.
  - Its corners are **not** all inside the unit square: they reach 0.594 along x or z, 0.650 from the middle, and 0.969 high. They stay inside a radius of 0.707 (half a unit square's diagonal), which is the circle that bounds a turned block.
  - `HintMeshes.Of` makes one `ArrayMesh` per kind.
  - `HintLayer` draws one `MultiMesh` per terrain chunk and kind, keyed `(Column, Row, Kind)`.
  - So every heap has the same shape, and only its turn, size and shade vary.
  - `HintFootprint.Reaches(Rubble)` gives the outline that the water test uses.

## Phase 1: The Schema Requires the Five Lists

**Goal.** `AnswerSchema.ResponseFormat` requires each of `airStrikes`, `ferryOrders`, `airDrops`, `missileLaunches` and `agreementDecisions` whenever `Fields(gates)` holds it, in strategic and battle schemas alike.

**Code.**

- In `AnswerSchema`, replace the single `productionOrders` block with a named list, `RequiredLists`. It holds six names in `EnvelopeContract.FieldOrder` order: `airStrikes`, `ferryOrders`, `airDrops`, `missileLaunches`, `productionOrders`, `agreementDecisions`.
- After `posture`, add each name of that list that `fields` holds, in that order. The required names are then:
  - `strategy`, `propaganda`, `orders`;
  - then `exitBattle` and `posture`, when offered;
  - then the offered lists.

  A strategic seat with everything on gets `strategy`, `propaganda`, `orders`, `posture`, `airStrikes`, `ferryOrders`, `airDrops`, `missileLaunches`, `productionOrders`, `agreementDecisions`.
- Replace the comment with one that says why.
  - A model that writes only the required fields would otherwise never strike, launch, ferry, drop or record a decision, and `[]` is a no-op in each reader.
  - The other four lists stay optional because filling each has a cost, or its `[]` means something:
    - `holdAutomaticFireAgainst` gives up shots.
    - `operations` retargets.
    - `memoryUpdates` churns.
    - `callbacks: []` clears.
- Make `RequiredLists` `public` and document it, so that the tests and the prompt read one list.

**Tests** (`AgentWars.Core.Tests`):

- `AnswerFormatTests`:
  - Rename `WithProductionRequired` to `WithListsRequired`. It appends to the copy's `required` each name of `AnswerSchema.RequiredLists` that the schema's `properties` holds, in that order.
  - Update its summary and remarks, and those of `EveryExportedResponseFormatIsTheReferences`.
  - The case that names `["strategy", "propaganda", "orders", "posture", "productionOrders"]` now expects the full list for its gates.
- Add a test: a battle schema requires `airStrikes`, `ferryOrders` and `airDrops` with an air unit, and none of them without one. Build the gates as `BattleSystemPrompt` does.
- Add a test: with agreements on, `agreementDecisions` is required. With them off, it is neither a property nor required.
- Adjust `PactRuleTextTests` only if it now fails.

Run: `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AnswerFormatTests|FullyQualifiedName~PactRuleTextTests|FullyQualifiedName~ConsultationReplayTests|FullyQualifiedName~BattleConsultationReplayTests"`.

**Documents.**

- `doc/ai-commander-prompts/assembly-contract.md`:
  - The "Required by the schema" bullet names all six lists, required when offered, with the reason above and the date December 29, 2026.
  - Fix the "Present by gate" bullet if it now reads wrong.
- `doc/hybrid-ai.md`: the required names in The reply row.
- `doc/ai-commander-prompts/tactical-prompt.md` §3.1: the three air lists are required when offered. The section says they are offered "when the opponent has air sub-units", words copied from the reference's document, but `BattleSystemPrompt.Build` offers them when the consulted side's own sub-units include air. Write what the code does.
- `doc/parity-gate.md`, Corrected Rules:
  - Add the sentence on entry 20 to the introduction.
  - Add row "20 The answer lists are required": By a list. `AnswerFormatTests.EveryExportedResponseFormatIsTheReferences` adds each offered list to the reference's required names.
  - Phase 2 adds its phrases to the same row.

## Phase 2: The Prompt Teaches Each Required List

**Goal.** Each newly required list gets an "Always send" sentence in the production wording, and the air sentences are in battle prompts too. Production keeps its sentence unchanged.

**The exact text.** Write these strings exactly. They are compared ordinally, so use `\"` for each quote in C#.

- `AnswerFormatText.Contract`, the `air` text:
  - It starts with `Top-level air actions: ` in place of `Optional top-level air actions: `.
  - After `airDrops[] entries use { "unitId" or "unitIds", "destination": "<hex code>" }.`, add three sentences:
    - `Always send "airStrikes", as [] only when no air unit should strike.`
    - `Always send "ferryOrders", as [] only when no air unit should ferry.`
    - `Always send "airDrops", as [] only when no air unit should drop its infantry.`
- The `missile` text:
  - It starts with `Top-level missile launches: ` in place of `Optional top-level missile launches: `.
  - After `each missile launches once and is spent.`, add `Always send "missileLaunches", as [] only when no missile should launch.`
- `DiplomacyRuleText.DecisionsParagraph`:
  - It starts with `"agreementDecisions": for an agreement` in place of `Optional "agreementDecisions": for an agreement`.
  - Its last sentence, `Omit the array to record nothing.`, becomes `Always send "agreementDecisions", as [] only when you record no decision.`
- `ProductionSubmitText`: no change. Confirm that every prompt with production on still holds `Always send "productionOrders", as [] only when no queue should change.`
- `AnswerFormatText.Example` and `EnvelopeContract.RepairSchemaText`: no change. The example keeps its fields, as it never showed the required `posture`. The repair text already shows every list.

**Tests.**

- `CorrectedPrompt.Phrases` (`AgentWars.Core.Tests/Support/CorrectedPrompt.cs`): add `Phrase.Exact` entries that turn the reference's text into the new text, one for each change above. Anchor each one on a phrase that occurs once per paragraph:
  - the two "Optional top-level" openings;
  - the `airDrops[] entries use { "unitId" or "unitIds", "destination": "<hex code>" }.` sentence;
  - `each missile launches once and is spent.`;
  - `Optional "agreementDecisions": for`;
  - `Omit the array to record nothing.`
- `CorrectedPromptTests`: add a case that translates a sample of the reference's air, missile and agreement paragraphs into the port's.
- Battle prompt comparisons:
  - `ExportedBattleSystemPromptTests` and `ExportedBattlePromptTests` compare the reference's battle text directly. Pass it through `CorrectedPrompt.Translate` before comparing, as `ElectronPrompt` does, and say why in a comment.
  - Check the other battle prompt comparisons (`BattleConsultationReplayTests`, `ExportedBattleTalkPromptTests`, `BattleMatchPromptTests`) for failures on the air sentence, and route them the same way.
  - A failure whose first difference isn't one of the new phrases is a real bug. Stop and report it.
- Unit tests of the texts, in `AgentWars.Core.Tests/Prompts/` beside the existing ones for `AnswerFormatText` and `DiplomacyRuleText`:
  - The contract holds the three air sentences with an air unit, and none of them without one.
  - It holds the missile sentence with a missile.
  - It holds the agreement sentence with agreements on.
  - A battle contract with an air unit holds the air sentences.

Run: `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Prompt|FullyQualifiedName~CorrectedPrompt|FullyQualifiedName~AnswerFormat|FullyQualifiedName~Battle|FullyQualifiedName~Talk|FullyQualifiedName~Consult"`. The filter is wide because every exported prompt holds these paragraphs, but it covers the Core project only.

**Documents.**

- `doc/parity-gate.md`:
  - Row 20 adds that `CorrectedPrompt` turns the reference's optional wording of the five lists into the "Always send" sentences, and that the battle prompt tests now translate too.
  - Name these sentences in the paragraph under the table that lists which entries change the prompts.
- `doc/ai-commander-prompts/assembly-contract.md` and `tactical-prompt.md`: wherever they quote or describe the optional wording.
- Search `doc/` for "Optional top-level" and "Omit the array to record nothing", and fix what you find.

## Phase 3: No Block, Heap or City Rubble Disk on Water

**Goal.** Blocks and rubble stay off every kind of water, on the world map and in battles:

- A stricter coast test counts a texel as water from about a quarter water share.
- A tactical cell whose terrain is `Water` counts as water.
- No city rubble disk is drawn on a cell whose center is water.

Two things are exempt:

- The marks of lost seaports and airports still show (decisions log).
- Trees, dunes and the other hints keep today's test, so they don't move.

**Code** (`AgentWars.Presentation`, unless a bullet names another project):

- `HintPlacement`:
  - Add `BuiltWaterLimit = 64` (a quarter of 255) beside `WaterLimit`. Its comment says why: the terrain blends water into coast texels below half, and a block or heap on that blend reads as standing in water.
  - `IsDry` uses `BuiltWaterLimit` for `HintKind.Block` and `HintKind.Rubble`, and `WaterLimit` for every other kind.
  - Add `public static bool IsWaterAt(MapSurface surface, WorldPoint point)`, for the disk rule below. It is true at or above `BuiltWaterLimit`, or off the frame.
- One wet-cell test, in `InfraMarks`: `public static bool IsWet(MapSurface surface, HexCell cell, TerrainKind terrain)` is true when the cell's center `IsWaterAt`, or when `terrain` is `TerrainKind.Water`. Every rule below that asks whether a cell is wet calls it.
- `UrbanSpots`:
  - `Prepare` gives a null spot to a cell whose `TacticalCell.Terrain` is `TerrainKind.Water`, as it does to a wet cell.
- The world map's wet set, `InfraMarks.WetCells(GameMap map, MapSurface surface)`: the map's urban cells that are **neither airports nor seaports** in the start data and are `IsWet`.
  - It must not live in `UrbanSpots`: with `effects-off=blocks` there is no `UrbanSpots`, and the disks show on every lost cell then.
- `BattleGround`:
  - `UrbanSpots` and `RubbleSpots` skip a cell whose `BattleCellView.Terrain` is `Water`.
  - Add `WetCells(BattleView view, MapSurface surface, IReadOnlySet<HexCell> ports)`: the battle's rubble cells that are not in `ports` and are `IsWet` with their `BattleCellView.Terrain`.
  - `ports` holds the cells that are airports or seaports in the map's start data. The view can't tell: a lost port's view has `Airport` and `Seaport` false (What the Planner Found).
- `InfraMarks`: replace `WithoutPieces` with `Drawn(ImmutableArray<InfraMark> marks, IReadOnlySet<HexCell> pieces, bool piecesLeftOut, IReadOnlySet<HexCell> wet)`. Keep it short, and document it.
  - A rubble mark is left out when its cell is in `wet`. The wet sets hold no port cells, so a lost port's mark stays.
  - A rubble mark is also left out when `piecesLeftOut` is true and its cell is in `pieces`.
  - City, airport and seaport marks never go.
- `AgentWars.Godot`:
  - `InfraLayer` gets `SetWet(IReadOnlySet<HexCell> wet)`, beside `SetPieces`, for a battle, and uses `InfraMarks.Drawn`.
  - On the world map, `InfraLayer` works out `InfraMarks.WetCells(_board.Map, ground.Surface)` itself, once, the first time it builds its close marks, and keeps it. The board's map and the surface don't change during a match, and the relief doesn't move water. So `MatchMap.cs` needs no new line.
  - `BattleBlocks` passes `BattleGround.WetCells(view, scene.Ground.Surface, ports)`, beside `SetPieces`. `BattleMap` makes `ports` once, where it makes `_named` from `content.Details?.Map`, from that map's `TacticalCells`. When `Details` is null, it uses the view's own `Airport` and `Seaport` flags.
  - `BattleBlocks.Show` then has six parameters, the most rule 10 allows. If it needs more, pass a small record.

**Tests** (`AgentWars.Presentation.Tests`):

- `HintPlacementTests`, on a surface built with `GroundFactory.Surface(frame, ..., water: ...)`, as `BattleGroundTests` does:
  - A block or heap whose outline touches a texel of share 80 is not dry.
  - A tree there is still dry.
  - `IsWaterAt` is true at 64 and false at 63.
- **A lake**, in `BattleGroundTests`. Build a surface that is land everywhere except a small disk of water texels well inside it, so a lake and not a coast. Then:
  - A battle city cell beside the lake keeps only dry blocks, and every kept block is dry by `IsDry` with `HintKind.Block`.
  - A rubble cell whose center lies in the lake is in `WetCells` and gets no heap.
  - A rubble cell whose center lies in the lake and that is in `ports` is not in `WetCells`, although its view says neither airport nor seaport, as a lost port's view does.
  - A cell whose terrain is `TerrainKind.Water` gets no block and no heap, and is in `WetCells`.
- `InfraMarks.WetCells` on `libya_egypt_sudan` or another map with lakes: it holds at least one cell, holds no airport or seaport cell of the start data, and every cell in it is `IsWet`.
- `UrbanSpotsTests`, on a real map with lakes from `MapFixture`:
  - Use `libya_egypt_sudan`, the map of the existing lake test (`HintPlacementTests.NoModelStandsOnWater`), or another map on which the test finds a hex with both urban cells and lake water. Assert that the test found at least one.
  - For every hex, every spot of `Standing(hex, 0)` and of `Fallen(hex, urbanCount)` has every corner of its mesh, turned and scaled as drawn, on a texel under `BuiltWaterLimit`.
  - Move the corner walk of `NoModelStandsOnWater` into a shared test helper rather than copying it.
- `InfraMarks.Drawn`:
  - A city rubble mark on a wet cell goes, whatever the switch says.
  - A rubble mark on a piece cell goes only when the switch says so.
  - City, airport and seaport marks stay, and so does the rubble mark of a lost port.

Run: `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~HintPlacement|FullyQualifiedName~UrbanSpots|FullyQualifiedName~BattleGround|FullyQualifiedName~InfraMarks|FullyQualifiedName~MapBoard"`, then the Godot checks.

**Documents.** In `doc/ux/map-surface.md`:

- **Never on water:**
  - Blocks and heaps take the stricter quarter-share test.
  - A water-terrain cell counts as water.
  - Other hints keep the half-share test.
- Where rubble disks are described, and under Known Deviations: no city rubble disk is drawn on a cell whose center is water, where the reference draws its fill, with the Urban blocks and rubble effect on or off. The reason is the owner's rule that rubble never lies on water. A lost port keeps its mark.

## Phase 4: Rubble Levels, Height Bands and Lighter Rubble

**Goal.**

- A heap takes its cell's level.
- Every High block is taller than every Medium block, and every Medium block taller than every Low block, with the hash spreading heights inside each band.
- Heaps and rubble disks are 25% lighter.

**One table of block bands, for both maps.** Put it in one new static class, `UrbanHeights` (`AgentWars.Presentation/Surface/UrbanHeights.cs`).

- Each band is a pair of **shares of the map's top height**:

  | Level | Band (share of the top) | Block width share |
  |---|---|---|
  | Low | 1/6 to 0.34/1.20 | 0.85 |
  | Medium | 1/3 to 0.70/1.20 | 1.0 |
  | High | 2/3 to 1 | 1.2 |

  So on the world map, whose top is 1.20, the bands are Low 0.20 to 0.34, Medium 0.40 to 0.70 and High 0.80 to 1.20 units.
- Write each share as a fraction of the world values, as the table does, and name it once. Give each a comment.
- The two tops, each named once:
  - `WorldTop = 1.20`.
  - `BattleTop = 0.5 * 1.15 * HintKinds.BattleBlockScale`, about 2.46 units. That is today's tallest battle block, so the tallest battle block stays where it is, about 0.75 units under a hovering piece.
- `Block(HintLevel level, double unit, double top)` gives `top * (low + unit * (high - low))`, in world units, where `unit` is the hash's value from 0 up to 1. Both maps call this one function, with `WorldTop` or `BattleTop`. No other code holds a band number.
- The battle keeps today's widths: 1.02, 1.2 and 1.44 units. That is `BlockWidth * BattleBlockScale` times the width shares.

**Rubble heights stay each map's own.** Each map keeps today's heap height, now with a mild step by level: ×0.8, 1.0 and 1.25 for Low, Medium and High. Heap width shares are 0.85, 1.0 and 1.2, the same as the blocks'.

- On the world map, a heap is `SizeOf(Rubble)` (0.075 to 0.15, from the hash) times its level's factor.
- In a battle, a heap keeps today's cluster heights (`Heights`, times `BattleBlockScale * RubbleHeightShare`) times its level's factor.
- Put the three factors in `HintKinds.StepOf(Rubble, level)`, and use them on both maps.

**The lighter color.**

- "25% lighter" means each channel mixed a quarter of the way toward white, `c + 0.25 * (255 - c)`, rounded half away from zero. That turns `#6B4533` into `#907466`.
- Set `MapColors.Rubble` to `#907466`, with a comment that gives the old color and the rule.
- The disks (`InfraLayer`) and the heaps (`MapPalette.HintOf(Rubble)`) both read it, on the world map and in battles, so nothing else changes.
- The heaps' sides stay the same share darker than the new color.

**Code.**

- `HintKinds`:
  - `StepOf(Rubble, level)` gives the rubble width shares and height factors.
  - `StepOf(Block, level)` keeps its width shares, and its height share becomes 1.0, because the band now carries the height.
  - Remove `BattleBlockStep`: with the height in the band, it would repeat `StepOf(Block, level)`. Battles call `StepOf`.
  - Search for every reader of `HeightShare` for blocks, and keep each one right. These tests assert today's factors and need rewriting:
    - `HintKindsTests.StepsRiseForEveryKindButRubble`: blocks now rise by their band, and rubble steps up by level.
    - `HintKindsTests.ABattlesBlockStaysUnderThePieces`: check `UrbanHeights.BattleTop` and the High band against the lift.
    - `HintKindsTests.HintsAreLowAndSizedSanely`: for blocks, check the world High band's top against the lift, since `SizeOf(Block)` no longer sets a block's height.
    - `BattleGroundTests`, where blocks are compared with `BattleBlockStep`.
- `UrbanSpots`:
  - Keep each cell's level and its hash value with its entry. The value is axis 3 of `HintPlacement.Unit`, as `ForCell` uses today.
  - `Standing` sets a block's `Scale` to `UrbanHeights.Block(level, unit, UrbanHeights.WorldTop)`, with `Height` 1.0 and `Width` from the level.
  - `Fallen` builds a heap from the same entry, from the rubble rule above and the rubble width, not from the block's banded scale.
- `HintPlacement.ForCell` tests the water at the widest rubble footprint (`BlockWidth * 1.2`, `HintKind.Rubble`), as it does for the block.
- `BattleCityCluster`:
  - Blocks no longer use the fixed `Heights` array. Each of the six takes `UrbanHeights.Block(level, unit, UrbanHeights.BattleTop)` as its final `Scale`, with `unit = HintPlacement.Unit($"{cell}:Block", index, 3)`, so index 0 keeps the world block's value. Don't multiply it by `BattleBlockScale` again.
  - Heaps keep `Heights`, times their level's rubble factor.
  - `BattleGround.RubbleSpots` now needs the levels: pass them as `UrbanSpots` does.

**Tests** (`AgentWars.Presentation.Tests`):

- `UrbanHeights`:
  - The bands don't overlap. Every High height is above every Medium height, and every Medium above every Low, for `unit` 0 and just under 1, with either top.
  - The world bands are 0.20 to 0.34, 0.40 to 0.70 and 0.80 to 1.20.
  - The battle top equals today's tallest battle block.
  - A battle band divided by a world band gives the same ratio for every level and both ends, so the two maps keep the same proportions.
- `UrbanSpotsTests`:
  - Replace `BlocksTakeTheirCellsLevelAndRubbleDoesNot` with a test that blocks and heaps both take their cell's level.
  - Losing cities never changes the level of any cell. Compare the `TerrainLevels.OfUrban` levels with the spots' levels before and after a loss. This is the rule that a level counts urban and rubble neighbors alike, which holds because the levels come from the start data.
- `BattleCityClusterTests` and `BattleGroundTests`: update what changes. A battle High block stands above every battle Medium block, and a battle heap of a High cell is 1.25 times as tall as the same heap at Medium.
- The existing checks that the tallest model ends under a hovering piece still pass. Find them with `FullyQualifiedName~Hint`.
- `MapPalettesTests`: `MapColors.Rubble` is `#907466`, and it equals the quarter-toward-white rule applied to `#6B4533`, computed with the formula in the test.

Run: `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Hint|FullyQualifiedName~Urban|FullyQualifiedName~BattleCity|FullyQualifiedName~BattleGround|FullyQualifiedName~TerrainLevels|FullyQualifiedName~MapPalettes"`, then the Godot checks, because `BattleBlocks` now passes the levels to `RubbleSpots`.

**Documents.**

- `doc/ux/map-surface.md`:
  - The blocks and rubble rows of the table, and the **Levels** bullets: the band shares and the two tops, the rubble steps, and that a level counts the start urban cells, so urban and rubble neighbors count alike.
  - The rubble color, wherever the document gives it.
  - `UrbanHeights` in the code map list of `AgentWars.Presentation` near the end of the document.
  - Under Known Deviations, in the existing entry on the rubble heap and disk: they are 25% lighter at the owner's request (December 29, 2026). The reference has no such disk color, only its hatched fill.
- `doc/ux-specification.md`, Terrain levels, if it gives the old factors.

## Phase 5: Blocks and Heaps in Scrambled Slots

**Goal.** Each block, and the heap that later replaces it, stands at one of thirteen fixed slots inside its own urban cell, with a turn, both chosen by a hash of H3 IDs. No two blocks' squares overlap, no block or heap is on water, and none is inside the coin's free circle. Where cells are too close for full-size blocks, the block and its heap are narrowed. A battle cluster is turned and ordered by the same hash.

**Heaps may spill.** The no-overlap rule binds the blocks' squares, not the heaps' outlines. A heap keeps today's size, takes its block's place, turn and width, and may reach slightly onto a neighbor in a dense city, which reads as scattered debris (decisions log).

**The rule.** Write it as a new pure class, `UrbanSlots` (`AgentWars.Presentation/Board/UrbanSlots.cs`), which `UrbanSpots.Prepare` calls **once for the whole map**, over every urban cell that may hold a block: in the map's tactical cells, not named, not an airport or seaport, not water terrain, and inside the latitude limit that `HintPlacement.ForCell` applies. One pass over the map is needed because cells of neighboring hexes can collide.

1. **Width.**
   - A block's width is its level's width, capped at `NearShare` (0.76) of the distance from its cell's center to the nearest neighboring cell's center, in world units: `min(BlockWidth * widthShare(level), NearShare * nearest)`.
   - All neighbors of `HexGrid.Disk(cell, 1)` count, urban or not. On a wrapping map, align each neighbor's X with the center's first.
   - The spot's `Width` share carries it (`width / BlockWidth`), so the client draws it with no change. The heap takes the same `Width`.
   - Heights don't change. Battle clusters take no cap (What the Planner Found, Spacing).
2. **Slots.**
   - Slot 0 is the cell's center, as today.
   - Slots 1 to 6 lie on an inner circle around it, at `InnerSlotShare` (0.25) of the cell's inradius, at angles `30° + k * 60°` plus a turn from the hash of the cell.
   - Slots 7 to 12 lie on an outer circle, at `OuterSlotShare` (0.5) of the inradius, at angles `k * 60°` plus the same turn.
   - The turn of the rings is `Unit($"{cell}:slot", 0, 2)` of a full turn.
   - The inradius is the mean distance from the center to the midpoints of the cell's boundary edges, in world units, from `HexGrid.Boundary`. On a wrapping map, align the boundary's X with the center's first, as `MarkLayer.Aligned` does, and give a slot point the frame's own X range back (`frame.WorldWidth`), so that a slot across the 180th meridian falls in the right terrain column.
   - A border cell, one with any neighbor outside its strategic hex, has slot 0 only, so no block moves toward another hex.
3. **Turns.** A block has six turns to try: `Unit($"{cell}:Block", 0, 2)` of a full turn (today's turn), then that plus 15°, 30°, 45°, 60° and 75°. A square repeats every 90°, so these cover it. The heap takes the block's turn.
4. **A valid candidate** (a slot and a turn):
   - is not within `HintPlacement.FreeRadius` of the coin;
   - is dry by `IsDry` at that turn, for a block at the cell's own width and for a heap at the same width (`BuiltWaterLimit`, from Phase 3).
5. **Overlap.** Two blocks overlap when their turned squares do (a separating-axis test on the four edge directions, with X aligned on a wrapping map). Write it as one method, `UrbanSlots.Overlap`, with a gap that widens both squares. Don't use circles.
6. **The fallback.**
   - A cell's fallback is slot 0 at the **lattice turn**: the turn that lines the square up with the cell's neighbors. Take `phi = atan2(dz, dx)` to each neighbor in world units, and the mean direction of `6 * phi`: the turn is `-atan2(sum of sin(6 phi), sum of cos(6 phi)) / 6`. The minus sign is there because the client's turn takes +X toward -Z.
   - A cell holds its fallback only when it is valid.
   - With the width cap, no two fallbacks overlap on any committed map. A test checks this.
7. **Choosing.**
   - First, every cell that has a valid fallback reserves it.
   - Then take the cells of the map in the order of `HintPlacement.Unit($"{hex}:{cell}:slot", 0, 0)`, with ties broken by cell.
   - A cell tries its slots in the order of `HintPlacement.Unit($"{cell}:slot", k, 1)` for k = 0 to 12, with ties broken by k, and at each slot its six turns in order.
   - It takes the first valid candidate whose square, with `SlotGap` (0.02 units), overlaps no square already taken and no fallback still reserved by another cell. Cells within `HexGrid.Disk(cell, 2)` are enough to check. Slot 0 is tested like any other slot.
   - A cell that finds none takes its fallback. It overlaps nothing: every square taken earlier was tested against it, and the fallbacks don't overlap each other.
   - A cell with no candidate and no fallback has no block, as a wet cell has none today. A cell whose center is wet or under the coin may still take another slot.
8. **Once.** `Prepare` chooses once, whatever is lost later. So a block never moves when a neighbor falls, and a heap lies where its block stood, at the same turn and width.
9. **The spot.** `Prepare` builds each spot itself, with the chosen point and turn, and the size and shade from axes 3 and 4 of `"{cell}:Block"`, as `ForCell` does today. It no longer calls `UrbanSpots.Spot` for the world map; battles still do, through `ForCell`.
10. **Battles.**
    - A battle cell's cluster stays centered on the cell.
    - Its ring keeps today's turn, `spot.Yaw`, which already comes from the hash of the cell's H3 ID. Don't add a second turn.
    - Its six positions are dealt to the six blocks in the order of `Unit($"{cell}:cluster", k, 1)`, with ties broken by k. A block keeps its own height, variant and stretch from its index, and takes the position, and the yaw of that position, that the deal gives it.
    - Do this in `BattleCityCluster`, and keep the cluster's water check.

Keep `UrbanSpots`' public methods and their meaning. `Standing`, `Fallen` and `FallenCells` still split the same list at the same place, and only the spot points, turns and widths change.

**Tests** (`AgentWars.Presentation.Tests`):

- `UrbanSlots`, on small hand-made cases:
  - `Overlap`: two squares side by side and clear; the same pair turned 45° and touching corner to corner; a pair across the 180th meridian of a wrapping frame.
  - A lone cell can take an offset slot.
  - Two cells closer than a block's full width get narrowed squares that don't overlap.
  - A wet candidate is skipped.
  - A border cell stands at its center.
  - A cell whose neighbors crowd it takes its fallback.
  - A cell on the 180th meridian of a wrapping frame gets slot points inside the frame's X range.
  - The same input gives the same places and turns twice.
- On real maps from `MapFixture` (`western_europe`, `northern_europe` and `eastern_europe`, the last two being the tightest), across every hex:
  - No two blocks' squares overlap, within a hex or across hexes. Use a coarse grid of buckets, so that the test doesn't compare every pair. Don't test the heaps' outlines.
  - No two fallbacks overlap, so the guarantee holds.
  - No block or heap is on water.
  - No slot is in a coin's free circle.
  - No block is wider than 0.76 of the distance to its nearest neighboring cell.
  - At least a tenth of the blocks stand off their cell's center, so the scramble is real.
  - `northern_europe` has narrowed blocks.
- Every spot of `Standing(hex, lost)` is also a spot of `Standing(hex, 0)`, and every heap of `Fallen(hex, lost)` has the point, turn and width of its cell's block.
- `UrbanSpotsTests` still pass, `PreparingTwiceGivesTheSameSpots` included. Where one compares a block's `Width` with the level's width share, expect the capped width instead.
- A battle cluster's six blocks keep the cluster's ring radii, and two cells give different deals.

Run: `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Urban|FullyQualifiedName~BattleCity|FullyQualifiedName~BattleGround|FullyQualifiedName~HintPlacement"`.

**Documents.**

- `doc/ux/map-surface.md`, the paragraph on where blocks stand: the thirteen slots on two rings, the turns, the hash, the border-cell rule, the width cap where cells are close, and that heaps may spill slightly. Add `UrbanSlots` to the code map list of `AgentWars.Presentation` near the end of the document, with `UrbanHeights` from Phase 4 if it is not there yet.
- Its Known Deviations: the reference draws no blocks, so the entry says that the slots and turns are the owner's choice, to break the lattice, and that blocks are narrowed where cells are close so that none collide.
- `doc/architecture-v1.md`, where it describes hint placement, if it names the cell's center.

## Phase 6: Heaps of Rubble That Vary in Shape

**Goal.** Heaps no longer all look the same. Each heap takes one of four heap shapes and its own squash and stretch, all from the hash of its cell. Heaps stay cheap to draw and low, keep today's size, and stay within one reach limit, so the water test still holds.

**The method** (decisions log): four fixed mesh variants and a small stretch per heap. Per-heap vertex jitter isn't possible, because a `MultiMesh` instance can't carry its own vertices.

- **The variants.**
  - `HintMeshData` gets four rubble piece tables in place of the one `Rubble` table. The first is today's table.
  - Write the other three by hand, in the same form: centers, widths, depths, heights, turns and tilts.
  - Give each six to nine pieces, with a different spread, such as one tall slab leaning on low pieces, a long low spill, or two clusters.
  - Every corner of every variant, after its tilt and turn, stays within a radius of `RubbleReach` (0.70) of the middle, along the ground, and at or under a height of 1.0 in mesh units. Today's table reaches 0.650 and 0.969, so it passes. Don't test against the unit square: today's table already reaches 0.594 along an axis.
  - A heap may reach past its block's square and spill slightly onto a neighbor (decisions log). The limit keeps a variant from growing much past today's heap. Put `RubbleReach` in `HintMeshData` with that reason. Don't shrink the heaps to fit the square.
  - Add `HintMeshData.RubbleVariants` (4) and `HintMeshData.Rubble(int variant)`.
- **The spot.**
  - `HintSpot` gets an `int Variant` init property, default 0. Every other kind leaves it at 0.
  - `UrbanSpots.Fallen` and `BattleGround.RubbleSpots` set it from `HintPlacement.Unit($"{cell}:Rubble", 0, 5)`, times 4, rounded down.
  - Each heap of a battle cluster takes its own variant, from its index.
- **The stretch.**
  - Each heap stretches along its own axes by factors from the hash: 0.85 to 1.0 along x, 0.85 to 1.0 along z, and 0.8 to 1.1 in height. Use axes 6, 7 and 8 of the same text.
  - A stretch never widens a heap past the width that Phase 5 gave it, and the water test takes all four variants (below), so no heap reaches water.
  - The stretch makes a heap at most 1.1 times as tall as the Phase 4 heap of the same level and size. With the High step of 1.25, the tallest world heap is then about 0.15 × 1.25 × 1.1 ≈ 0.21 units, against 0.15 today, still far under a piece.
  - Put the three ranges in named constants in `HintKinds`, with comments.
  - `HintSpot` gets `StretchX` and `StretchZ` init properties, default 1.0, and the height factor goes into `Height`. All three go into the instance transform.
- **Drawing.**
  - `HintLayer` keys its groups by `(Column, Row, Kind, Variant)`, and caches one mesh for each kind and variant, through `HintMeshes.Of(kind, variant)`.
  - `Place` multiplies the block or heap scale by `StretchX` and `StretchZ`.
  - This adds at most three more draw calls for each chunk that has heaps, and no new shader.
  - The lined shader's lines come from each variant's own mesh, as they do today.
- **The footprint.** `HintFootprint.Reaches(Rubble)` must bound every variant. If it is worked out from the mesh, work it out from all four tables. If it is a fixed list, check it with a test, and widen it if a variant reaches past it.

**Tests** (`AgentWars.Presentation.Tests`):

- Every corner of every variant is within `RubbleReach` of the middle and at or under height 1.0.
- `HintFootprint.Reaches(Rubble)` covers every corner of every variant at every turn.
- The four variants differ.
- On `western_europe` with every city lost, all four variants occur, and a heap's variant and stretch are the same over two prepares.
- The water corner walk from Phase 3 uses each variant's own corners and still finds no wet corner.
- No test asks heaps to clear each other: they may spill. The Phase 5 overlap test stays on the blocks.

Run: `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Hint|FullyQualifiedName~Urban|FullyQualifiedName~BattleGround|FullyQualifiedName~BattleCity"`, then the Godot checks.

**Documents.**

- `doc/ux/map-surface.md`, the rubble row of the table: four heap shapes with the stretch ranges, chosen by the cell's hash. Add the shapes to the Known Deviation on the rubble heap.
- `doc/architecture-v1.md`, the paragraph on hints: a batch is now one for each terrain chunk, hint kind and heap shape.

## Phase 7: The Wall Geometry

**Goal.** One pure function turns a cell's ring, its level and `R` into the solid parts of its wall, in plane coordinates, with every number from the walls spec. Nothing is drawn yet.

**Code** (`AgentWars.Presentation/Board/`):

- `WallDimensions`, a static class of named constants, each with a comment. Use `R = PieceGeometry.Radius`. The spec's text decides any doubt.

  | Constant | Value |
  |---|---|
  | Low bastion | 0.24 R high, 0.20 R wide, arms 0.15 of the edge |
  | Tall bastion | 0.46 R high, 0.32 R wide, arms 0.19 of the edge |
  | Low curtain | 0.15 R high, 0.10 R wide |
  | Tall curtain | 0.34 R high, 0.10 R wide |
  | Wall line | 0.90 of the outline |
  | `CapColor` | `#EFE6CF`, as an `RgbColor` |
  | `Sink` | 0.10 R, how far a wall reaches below the terrain |
  | `SamplesPerEdge` | 8 |
- `WallPart`: a record of one solid part, with:
  - a center line, as a list of plane points;
  - whether that line is closed. The curtain is closed. A bastion is an open line of three points, from one arm's end through the corner to the other arm's end;
  - its width;
  - its height above the terrain.
- `FortificationWalls.Parts(IReadOnlyList<PlanePoint> ring, int cornerCount, int level)` gives the parts for levels 1 to 4, and none for 0.
  - The corners are the first points of `FortificationTicks.Edges(ring, cornerCount)`, and the center is their mean.
  - Each wall-line corner is `center + 0.90 * (corner - center)`.
  - The levels:
    - Level 1 gives six low bastions and no curtain.
    - Level 2 adds the low curtain.
    - Level 3 has tall bastions and the low curtain.
    - Level 4 has tall bastions and the tall curtain.
  - Each arm runs along its own edge of the wall line, for the level's share of that edge's length.
- `FortificationWalls.Band(WallPart part)` gives a part's left and right outlines, offset by half its width.
  - The joins are **mitered**, so the corners are sharp.
  - The ends of an open part are square.
  - Both the Godot mesh and the 2D drawings use it.
- `FortificationWalls.CornerCount(HexCell cell)` gives 5 for a pentagon (`HexGrid.Pentagons` of the cell's resolution) and 6 otherwise. It replaces `Math.Min(ring.Length, 6)`.
- `FortificationWalls.Samples(WallPart part)` gives the points along the center line where heights are read: every corner, plus `SamplesPerEdge` even steps along each straight run. Each sample has its left and right points.

**Tests** (`AgentWars.Presentation.Tests/Board/FortificationWallsTests.cs`):

- On a regular hexagon:
  - Level 1 has 6 parts, all bastions.
  - Level 2 has 7, one of them a closed curtain.
  - Levels 3 and 4 have tall bastions.
  - Level 4's curtain is 0.34 R high.
  - Level 0 has no parts.
- At every level, every bastion is taller than every curtain.
- Each wall-line corner is 0.90 of the way from the center to its corner.
- On an irregular ring, each arm is 0.15 or 0.19 of its own edge.
- On a hexagon curtain, `Band`'s outer outline lies half the width out from the wall line, measured along each edge's normal, with sharp corners.
- A pentagon cell from `HexGrid.Pentagons` gives five bastions and a five-sided curtain.
- The whole wall stays inside the cell's ring.

Run: `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~FortificationWalls|FullyQualifiedName~BoardHelpers"`. The tests of `FortificationTicks` are in `BoardHelpersTests`.

`Parts` reads `R` from `WallDimensions`, which uses `PieceGeometry.Radius`. That is right for battles only if battle pieces are drawn at that radius (the check in What the Planner Found). If they are not, give `Parts` the radius as a fourth parameter instead.

No document changes yet: nothing a player sees has changed.

## Phase 8: Walls on the Map

**Goal.**

- Fortified hexes and battle cells show walls, lit and shadowed, with cream caps and sides in the side color.
- The ticks are gone from the map.
- Walls show and hide exactly where ticks did.

**Code** (`AgentWars.Godot/Terrain/`):

- **`WallLayer`**, which replaces `MarkLayer`.
  - It keeps the same public surface (`Show(MapBoard)`, `Show(IReadOnlyList<HexMarks>)`, `Refresh(DrawnGround)` and `IGroundLayer`).
  - It keeps the same caching by column, and the same `Aligned` handling of the 180th meridian.
  - Delete `MarkLayer.cs` and `MarkLayer.cs.uid`. In `MatchMap` and `BattleMap`, change only the type, on the lines that make and hold the layer.
  - The guardrail `GodotScriptUidTests` wants a tracked `.cs.uid` beside every tracked script. The final stage's Godot import writes `WallLayer.cs.uid`: keep it, and don't remove it with the `git checkout -- AgentWars.Godot/Assets` step, which touches only `Assets`.
- **For each hex or cell with level 1 or more:**
  - Take its parts from `FortificationWalls.Parts`, with the ring in plane coordinates as `MarkLayer.AddHex` builds it, and the corner count from `FortificationWalls.CornerCount`.
  - For each sample of each part, read `DrawnGround.HeightAt` at the center line point. The cap is level across the width, at that height plus the part's height.
  - The bottom is the lower of the heights at the left and right points, minus `Sink`.
  - Build the cap strip, the outer and inner sides, and a flat end at each end of an open part, with normals for lighting.
- **Materials:**
  - Each column mesh has one cap surface, and one side surface for each wall color in that column. `ModelPaint` paints one uniform color, with no vertex colors, so a column that holds hexes of three controllers has three side surfaces.
  - Sides use `ModelPaint` with:
    - the hex's `TickColor`, through `TokenLayer.ToColor`;
    - the pieces' roughness and metallic values;
    - `PieceRim.None`.

    Keep one material for each color.
  - Caps use `ModelPaint` with `WallDimensions.CapColor` and no snow.
  - Register each material with the scene's weather uniforms, as the pieces do. Find how `TokenLayer` gets its `WeatherUniforms`.
- **No snow on caps:**
  - Add a uniform `takes_snow`, default 1.0, to `model_weather.gdshaderinc`. Multiply the snow share by it, and comment why.
  - Add a `bool Snow = true` member to `ModelPaint` that sets the uniform.
  - Caps take the wet look: the spec asks only that they take no snow and stay cream.
  - Every other model keeps the default.
- **Draw order:**
  - Add `MapDrawOrder.FortificationWalls`, right after `UpperCloudSheet` in the order list. Walls then draw after the cloud sheets, so the cloud doesn't cover them, and before the ground disks, the names and the pieces.
  - The numbers from `StateBorders` (-21) to `InspectionLabels` (-7) are consecutive, so no whole number lies between `UpperCloudSheet` (-14) and `InfraDisks` (-13). Lower every value from `StateBorders` to `UpperCloudSheet` by one (`StateBorders` -22 … `UpperCloudSheet` -15), and give `FortificationWalls` -14. `HeatShimmer` stays -30 and the rest stay. Code reads the constants by name, so only the values change.
  - Update `MapDrawOrderTests`, with a case that the walls come after `UpperCloudSheet` and before `InfraDisks`.
  - Use the new value as the walls' render priority.
- **Shadows:** walls cast shadows and receive them as any model does: set `CastShadow` to on, where `MarkLayer` set it off. No soft ground shadow.
- **No input:** no collision shapes, so a click or a hover acts on the hex beneath, as today.
- **Hiding stays where the data puts it:** the world map's marks come only for explored hexes, and the battle sends `[]` while T is held. Change neither.

**Tests and checks.**

- `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~MapDrawOrder|FullyQualifiedName~FortificationWalls|FullyQualifiedName~BattleGround|FullyQualifiedName~MapBoard"`.
- The Godot checks.
- If a Presentation helper grows for the mesh, such as the sample heights, test it there.

**Documents.**

- `doc/ux/map-surface.md`:
  - The Fortification Ticks section becomes Fortification Walls, with the levels, sizes, colors and placement from the spec.
  - The unexplored-hex row says no wall.
  - The close-view note under Known Deviations becomes "walls stay on the hex at the close view".
  - The weather text says that caps take no snow and that walls draw as if the cloud were not there.
  - Add a Known Deviation: walls where the reference draws flat ticks, at the owner's request.
- `doc/ux/input-map.md`: T, held, hides the terrain fill and the fortification walls of a battle.
- `doc/combat-rules-v4.md`: the visibility line that names ticks.
- `doc/how-to-play.md`: the sentence and the picture's alt text that say fortified cells show ticks. The final stage retakes the picture itself.
- The code map near the end of `doc/ux/map-surface.md`: `WallLayer` in place of `MarkLayer` under `AgentWars.Godot/Terrain`, and `FortificationWalls` and `WallDimensions` under `AgentWars.Presentation`.
- Search `doc/` for "tick", "fortif" and `MarkLayer`, and fix every place that still describes ticks on the map.

## Phase 9: The Legend, the Token and the Old Tick Code

**Goal.** The legend's Fortified chip and the fortification token picture show a level 4 wall seen from above, and no code draws ticks.

**Code.**

- `LegendChip`: on the Fortified row, draw the `FortificationWalls.Band` outlines of a regular hexagon's level 4 parts, filling the chip, as filled polygons over the urban fill.
  - Use the chip's color, which is seat 1's map color, as the ticks used.
  - Rename `LegendRow.Ticks` to `Wall`, with its remarks.
- `TokenDocShots.AddFortification`: draw the same flat level 4 wall in seat 1's color, at the picture's hex size, with the same shared function.
- Remove `FortificationTicks.Segments` and its private helpers once nothing calls them. Then make these renames:
  - `FortificationTicks` becomes `FortificationOutline`. `PerEdge` becomes `Level`, `MaxPerEdge` becomes `MaxLevel`, and `Edges` keeps its name. Keep the level calculation exactly as it is.
  - `HexMarks.TicksPerEdge` becomes `FortificationLevel`, `TickColor` becomes `WallColor`, and `BattleGround.Ticks` becomes `BattleGround.Walls`, with every caller and comment.
  - `TickSegment`, which the rubble hatch still uses, becomes `PlaneSegment`.
  - Every test whose name says ticks.
- Search the code for "tick" in fortification contexts (`grep -rni "tick" --include=*.cs`, then read the fortification hits), and fix each name and comment.

**Tests.**

- `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Fortification|FullyQualifiedName~BoardHelpers|FullyQualifiedName~Legend|FullyQualifiedName~BattleGround|FullyQualifiedName~MapBoard|FullyQualifiedName~Urban"`.
- The Godot checks.

**Documents.**

- `doc/ux/terrain-legend.md`: the Fortified chip, and its deviation on seat 1's color.
- `doc/how-to-play.md`: the Fortification token's text in the units table, if it describes ticks.
- `doc/naming-conventions.md`, if it lists a renamed symbol.
- Search `doc/` for every renamed symbol.

## For the Later Stages

- **Try the feature.** Use a scratch `APPDATA`, `LOCALAPPDATA` and `matches=` folder, no model and no key.
  - Compare with the walls spec's pictures, and walk its 23 Acceptance Checks.
  - At the close view, on the map and in a battle, look at a lake city (for example on `libya_egypt_sudan`) and at a coastal city. Check for blocks, heaps and disks on water, and check that a lost port keeps its mark.
  - Look at a Low or Medium city and at a High core, for the scramble and the height bands, on both maps.
  - Look at the lighter, varied heaps and disks.
  - Look at a dense city in the south of `northern_europe` or `eastern_europe`: no two blocks overlap, and the narrowed blocks still read as a city. Heaps may spill slightly.
  - Rotate the camera with walls in view. Check whether a wall hides a build panel or an order line, and list every case where one does. Look at the bottom edge of the view too, where the rays are flattest, about 32° from the ground at the close view's 55° tilt. On flat ground a panel's lower edge (`PanelGeometry.Clearance`, 0.96 units) stands above the tallest wall part (0.92 units), so a wall should hide a panel only on a slope. The walls spec asks for the panel to be drawn in full in such a case, so report any case you find, with a picture, and don't change the draw order on your own.
  - With `effects-off=blocks`, look at a lost lake or coast city: no rubble disk lies on water, and a lost port keeps its mark.
  - Check that a block moved to a slot doesn't cover an airport or seaport glyph or a city's yellow disk on the next cell.
  - Note the global map's time from start to first picture against about 15 seconds, since `UrbanSpots.Prepare` now tries up to thirteen slots and six turns per cell.
  - Look at a fortified hex in snow for cream caps.
- **Pictures.** The final stage retakes these with `python -m tools.doc_shots --only …`, with a scratch folder outside the repository:
  - `doc/media/fortification-map.png` and `doc/media/token-fortification.png`;
  - every other documentation picture that shows cities or rubble. Run `python -m tools.doc_shots --list`, then look at each current picture in `doc/media/` to decide.
- **Archive.** The pull request run moves the walls spec, its media folder, this plan and the decisions log to `.spec/completed/2026-12/`.
