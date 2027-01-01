# Cities at a Distance Execution Plan

## Goal

As the strategic map's view pulls back, neighboring city blocks are drawn as one larger block and neighboring heaps of rubble as one larger heap, so that a city keeps reading as buildings. The close view and every tactical (battle) map stay as they are.

The source is [2027-01-01-cities-at-a-distance-visual-spec.md](2027-01-01-cities-at-a-distance-visual-spec.md), called "the spec" here. The decisions log is `2027-01-01-feature-city-blocks-lod-decisions.md`.

**Order of authority:** User rows in the decisions log, then this plan, then the spec. Where the table below departs from the spec, follow the table.

## Where the User's Answers Replace the Spec

| Topic | The spec says | Build this |
|---|---|---|
| Start of merging | Merge below 15 px, whatever the zoom | Never merge while the close view shows. Zooming out, merging starts past a camera distance of 25.3, where the close view ends. Zooming in, it ends by 23.7, before the close view returns at 22.2. Outside it, follow the table of steps |
| Street lines | Full at 19 px, gone at 15 px | Full at the nearest zoom and gone by the end of the close view, or at 15 px when that comes later on a large screen |
| Widest views | 4 by 4 is the last step | Two more steps: 6 by 6 below 3.3 px and 8 by 8 below 2.5 px |
| Under the hex's piece | Nothing merged lies there | Merged **heaps** lie there where cells are lost. Merged **blocks** keep out. Smoke prefers heaps outside |
| The 35% rule | A group under 35% shows nothing | The same, but every hex with a block shows at least one merged block or heap at every step. A hex that can only ever show heaps keeps one heap once it has lost a city that shows one now |
| Block footprint | 78% of the span of the filled squares | 78% of the largest rectangle of clear squares inside that span |
| Block on a slope | Not mentioned | The block starts at the lowest ground under it, and its roof stays at the height it has over its middle |
| Heap size | Scaled up with the step, may spill | Narrowed until it is inside its hex and on dry land. Its height grows by the square root of the squares that it spans, so a small heap never becomes a spike |
| Share of heaps | Within one group, one change for each loss | Losses apply in their fixed order and a heap never turns back into a block. Usually within one group, and up to about four off in a few hexes. One loss may change up to three small groups |
| Smoke | Plume size in proportion to the step | Plumes grow by the lights' factors, and a hex has fewer of them. Both stop growing at the 4 by 4 step |
| Square size | Measured near the middle of the view | One typical size for each map, so panning changes nothing, also on the global map |
| Building width | 14 to 30 px at every distance | About 10 to 19 px for a full group between 25 and 130 units at 1080p on Western Europe, falling to about 9 px at its widest view. A group at a city's edge can be narrower |

**Changed in the review,** after the user saw the built look, and recorded in the decisions log. These replace the numbers in this table and in the phases below: a group is drawn from 2 blocks (3 from 4 by 4 on) and not by the 35% rule, a block's rectangle may take in open ground between its blocks and is at most 2 to 1, a wide low block is raised to 0.35 of its shorter side, and a merged heap spreads to 3 times as a single one does.

**Tactical maps do not change in any respect:** blocks, heaps, street lines and their fade (6 and 3 px), lights, smoke and tint.

## Facts Measured on the Branch

A scratch console program loaded the map packs, prepared `UrbanSpots` with the Miller projection, and read `StreetLattice.Spacing`, `UrbanSpots.Standing` and the street patches. It prototyped the grouping below. Pixels come from `height / (2 * distance * tan(22.5°))` for each world unit. Times are from the development machine.

- **Camera:** 45 degree vertical field of view, nearest distance 20, tilt 55 degrees up to distance 120. The close view ends at 25.3, which is `CameraPose.MinDistance / CloseViewGate.ReachableHide`.
- **Hexes:** about 10 units wide. A piece hovers 3.2 units up, and no block stands within 1.9 units of a hex's middle (`HintPlacement.FreeRadius`).

| Map | City hexes | Blocks | Square size: lowest, median, highest | Largest distance (16:9) |
|---|---|---|---|---|
| Western Europe | 184 | 16,219 | 0.228, 0.239, 0.264 | 209 |
| Global | 199 | 5,581 | 0.224, 0.320, 0.603 | 258 |
| Northern Europe | 77 | 2,959 | 0.179, 0.196, 0.229 | 229 |
| Southern Asia East | 170 | 4,307 | 0.263, 0.288, 0.333 | 399 |

Median square in pixels on Western Europe:

| Window height | Distance 20 | 25.3 | 38 | 60 | 100 | 209 |
|---|---|---|---|---|---|---|
| 1,080 | 15.6 | 12.3 | 8.2 | 5.2 | 3.1 | 1.5 |
| 1,440 | 20.8 | 16.4 | 10.9 | 6.9 | 4.2 | 2.0 |
| 2,160 | 31.1 | 24.6 | 16.4 | 10.4 | 6.2 | 3.0 |

By estimate from hex sizes, squares are about 15 px in the owner's close screenshot and 7 to 8 px in the far one. The spec says 30 and 10.

With the 35% rule and no fallback:

| Step | Groups, Western Europe | Hexes that show nothing | Groups whose span holds a square where no block may stand |
|---|---|---|---|
| 2 | 4,805 | 7 | 910 (19%) |
| 3 | 2,053 | 22 | 1,211 (59%) |
| 4 | 1,235 | 35 | 985 (80%) |
| 6 | 525 | 66 | 512 (98%) |

- **Spec error:** it says a merged block stays off water, other hexes and the middle because its squares passed those tests. The last column shows that this is false, which is why blocks are fitted.
- **Share of heaps:** with the rule in Phase 3, the difference passed one group in 4.4% of 7,805 loss counts at step 2 (worst 3.9), 0.8% at step 3 (worst 2.3) and 1.0% at step 4 (worst 2.4). At steps 6 and 8 it never did. A second program on other maps gave no worse number, and hexes with 20 or more groups and about half their blocks lost had 40% to 60% heaps at steps 2 to 4 on Western Europe and the global map.
- **What the present checks of a square cover:** a clear square is dry over its whole side, but only its middle is tested against the middle circle, and only the block's own side against the hex border. So a fitted block left its hex in 2 of 4,812 groups at step 2 on Western Europe and 8 of 1,620 on the global map, and a corner reached up to 0.16 units into the circle, as blocks do today.
- **Hexes with heaps only:** 3 on Western Europe and 11 on the global map have no square for a block. Without a rule of their own, up to 3 and 11 of them show nothing after a loss at the wide steps, and `PieceCells` has taken their flat disks away too.
- **Draw groups:** on Western Europe all six steps make at most about 1,120 groups of blocks and 2,190 of rubble, which is the most of all 24 maps. Each uses one slot of Godot's buffer for instance uniforms, which holds 4,096 nodes by default (65,536 values, 16 for each node). Today's share is at most about 700.
- **Loss order:** cities are lost one cell at a time, in cell order, about three blocks each.
- **Commit 3728f174 (rubble in the middle)** changed `UrbanSpots` and `SmokeSources.ForBoard` only. Battles use `BattleGround`, `BattleCityCluster` and `SmokeSources.ForBattle`, which it did not touch.

## Design

### Words

- **Step:** 1, 2, 3, 4, 6 or 8 squares along each side of a group.
- **Block square:** a square that holds a block in `UrbanSpots`. It holds a heap once its cell is lost.
- **Ruin square:** a square that only ever holds a heap (`CellSpots.Ruins`), in the middle circle or in a cell with no clear square.
- **Clear square:** a square where a block may stand, filled or not (the `squares` list that the streets draw).

### Types

All rules go in `AgentWars.Presentation/Board`, with no Godot type. `AgentWars.Godot/Terrain` only draws. No protocol, host or core change is needed.

| Type | Role |
|---|---|
| `CityMergeScale` (static) | The steps, pixel boundaries, hold, line strength, growth and plume count |
| `CityMergeBlend` | The step shown, the step leaving and how far the change has gone |
| `MergedGroup` (record) | One group of a hex: its squares, fitted rectangle and heap |
| `MergedGroupCutter` (static) | Cuts a hex into groups and fits them |
| `MergedRubble` (static) | Chooses which groups are heaps for a number of lost cities |
| `MergedCities` | Prepared once on the loading worker. Gives blocks, lights and smoking heaps by step, hex and losses |
| `HintGroupKey` (Godot, record struct) | Column, row, kind, variant and step of a group of models |
| `HintGroupPlacer` (Godot, static) | Stands a group's models on the ground |

### Keeping Battles Apart

- New methods are called only by `MatchMap`, which draws matches and recordings. Never by `BattleMap`, `BattleBlocks` or `MapScene.Follow`, which battles share.
- A battle draws step 1 with the block and rubble shaders it uses today. The world map gets its own two shader files, which define `CITY_MERGE`. Everything new in `hint_lined.gdshaderinc` is inside `#ifdef CITY_MERGE`.
- New uniforms in the street, light and smoke shaders default to 1.0 and only multiply, so a battle that never sets them draws what it draws now.
- Put nothing new in `city_light.gdshaderinc` or `weather_look.gdshaderinc`. `hint_lined.gdshaderinc` includes both for the rubble, so a uniform there would also reach a battle's rubble, and `presence` would be declared twice in the world's rubble shader, which does not compile.
- `StreetSizes.FullPixels` and `GonePixels` stay 6 and 3.
- Do not edit `BattleCityCluster`, `BattleGround`, `BattleBlocks` or `BattleMap`.

## Rules for Every Phase

- Work in order. Each phase builds with no warnings, passes its tests and can be committed alone. Commit only if your run has permission.
- Run only the targeted tests listed. Run `dotnet build` first and confirm it succeeded.
- **Each phase runs `BattleCityUnchangedTests`.** If one of its values would change, the code is wrong. Never update the values.
- Follow `.cursor/rules/`: orienting comments with all four parts where the rule asks for them, files at most 600 lines (`MatchMap.cs` has 597 and `MapScene.cs` 521 now), at most 6 parameters, and no plan labels in code, documents, commits or the decisions log.
- A phase that adds a script or shader to `AgentWars.Godot` also adds its `.uid` file, as every other one has. After `dotnet build`, run `& $env:GODOT_PATH --headless --path AgentWars.Godot --import` with a scratch `APPDATA` and `LOCALAPPDATA`. It makes the file, and does not prove that a shader compiles.
- Hash only through `HintPlacement.Unit`. Never use `Random`, `string.GetHashCode`, or the order of a `Dictionary` or `HashSet`. Sort by column and then row first.
- Two other pull requests share files with this work: #79 (the miniature blur, merged into `main` after this branch left it) and #78 (join retries, open). Keep edits to `doc/ux/map-surface.md`, `doc/how-to-play.md` and `doc/architecture-v1.md` to the city paragraphs. Do not edit `EffectRows.cs`.
- Log judgment calls that this plan leaves open.

## Phase 1: Pin Battles and Add the Distance Rules

### Battle Pin

Write this test **before any other change**, in `AgentWars.Presentation.Tests/Battles/BattleCityUnchangedTests.cs`. Use `BattleSamples` as `CityLightTests` does, and record the values from the unchanged code.

- **Placements:** for low, medium and high cells, turn each list into text with four decimals in the invariant culture, hash it with SHA-256 and compare it with a stored constant. Cover the blocks, heaps, street patch, lights and the plumes of `SmokeSources.ForBattle`. Put X, Z, yaw, scale, height, width, stretches, shade and variant in the text. Keep the hashing in one small helper.
- **Numbers:** street fade 6 and 3, `BattleSpacingShare`, `BattleBlockScale`, `UrbanHeights.BattleTop`, `SmokeLook.BattleScale`, `PlumesPerCell`, `MostBattlePlumes`, `BlocksPerBattleLight`, and the light and smoke distances.

Name each field that goes into the text and never use a record's own `ToString`, because later phases add properties to `HintSpot` and `SmokePlume`. Negative zero and a different list order both change a hash. Round first, then write negative zero as zero, and sort cells before hashing. The pull request checks run this test on Linux too, so hash only rounded numbers and `\n` line ends.

### `CityMergeScale`

- `Steps`: 1, 2, 3, 4, 6, 8.
- **Boundaries:** step 2 below 15 px, 3 below 8, 4 below 5, 6 below 3.3, 8 below 2.5.
- `SquarePixels(squareSize, distance, viewportHeight)`, with the formula under Facts.
- `NearPixels(squarePixels, distance)` is `max(squarePixels, 15 * CloseEnd / distance)`, where `CloseEnd` is `CameraPose.MinDistance / CloseViewGate.ReachableHide`. It is at least 15 exactly while the camera is in the close view or squares are 15 px or more.
- **Table step:** 1 when `NearPixels` is at least 15. Otherwise 2 or more, from the boundaries with the plain square pixels. A square above 15 px outside the close view is also step 1, by the same formula.
- `StepFor(squarePixels, distance, current)` adds the hold, which is the smaller of 1 px and a tenth of a boundary. In this order:
  1. With no current step, or a table step at or above the current one, give the table step. So a coarser step applies at once.
  2. When near pixels are at least 15 plus its hold (16), give step 1, whatever the plain square pixels are. A small window has far less than 8 plain pixels in the close view, and a walk through every boundary would leave it merged there.
  3. Otherwise walk finer from the current step, one step at a time and never to step 1. Each move needs plain square pixels past that boundary plus its hold. The walk also stops at the table step when that is above 1. A current step of 1 stays 1.
- `LineStrength(squarePixels, distance)` is 0 at 15 near pixels and 1 at `min(19, 15 * CloseEnd / CameraPose.MinDistance)`, with a straight line between. The caller also multiplies it by how far step 1 is shown (Phase 6), because the hold keeps step 2 up to 16 near pixels, where this is already 0.25.
- `Growth(step)` is `1 + 0.45 * (min(step, 4) - 1)`, so 1, 1.45, 1.9, 2.35, 2.35 and 2.35. A hex has at least one plume, so growing further would give steps 6 and 8 two and three times the smoke of step 1, with puffs over half a hex wide.
- `PlumesPerHex(step)` is `max(1, round(6 / growth²))`, so 6, 3, 2, 1, 1 and 1. Use `SmokeLook.PlumesPerHex` for the 6.

### `CityMergeBlend`

`Advance(int wanted, double seconds, bool reduced)`, with the properties `Shown`, `Leaving` (null at rest) and `Progress` from 0 to 1.

- The first call shows the wanted step at once.
- A change takes 0.25 seconds, or 0.15 with reduced motion. A call counts at most 0.1 seconds, so a slow frame never makes it a sudden swap.
- A new wanted step during a change waits until the change ends. Then it goes straight to the newest wanted step.
- `PresenceOf(step)` is `Progress` for the shown step, 1 minus it for the leaving one, and 0 for the others. At rest the shown step has 1.

### Tests

`CityMergeScaleTests` and `CityMergeBlendTests` in `AgentWars.Presentation.Tests/Board`:

- Every boundary from both sides, and the hold in both directions.
- A small window (height 480) that zooms in from step 8 to distance 20 lands on step 1.
- At every distance from 20 to 25.3, step 1 from any earlier step except inside the hold, for squares of 0.18 to 0.60 units and heights of 480 to 2,160. From distance 22.2 inward (where the close view turns on) it is step 1 from any earlier step with no exception.
- The line strength is 1 at distance 20 and 0 whenever the table step is above 1.
- Western Europe at height 1,080: distance 20 gives 1, 30 gives 2, 60 gives 3, 80 gives 4, 100 gives 6 and 209 gives 8.
- The blend never ends in one call, goes to the newest wanted step, and the presences of two steps add up to 1.

**Run:** `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~CityMerge|FullyQualifiedName~BattleCityUnchanged"`

## Phase 2: Cut and Fit the Groups

### Exposing the Prepared City

`UrbanSpots` already holds the cells, spots and hex middles. Keep the lattice and clear squares of each hex too, and add an internal accessor that gives a small record for a hex. Keep every public result the same. Move the record types to their own file if `UrbanSpots.cs` nears 600 lines.

Add `UrbanSpots.SquareSize`, the median lattice spacing of the hexes that have a block. It is 0 when there is none.

### Cutting

For each hex and each step above 1:

1. A square is the floor of `StreetLattice.GridOf` at its middle. Its group is the **floor** of each coordinate divided by the step. C# integer division rounds toward zero and would be wrong for negative squares.
2. Gather the block squares and ruin squares of each group, each with its cell's place in the hex's loss order. Key them by column and row, so that a square counts once.
3. `needed` is `ceil(0.35 * step * step)`: 2, 4, 6, 13 and 23.
4. A group with at least `needed` block squares is a **built** group. Its ruin squares are ignored.
5. When no group of a hex is built and the hex has blocks, the group with the most block squares is built. Ties go to the lower hash of `{hex}:merge:{step}:{column}:{row}`.
6. Every other group that holds a block or ruin square is a **rubble** group. It shows a heap once its lost squares, of both kinds, reach `needed`. A ruin in a cell's own middle can fall in the same square as a block: the block square wins.
7. In a hex with no block square, the group that holds the first ruin square in loss order needs only one lost square. The choice is fixed, so its heap never moves to another group.

### Fitting a Block

1. Take the span of a built group's block squares: lowest to highest column and row.
2. Pick the rectangle inside the span that is made only of clear squares and has the largest area. Break ties by the most block squares inside, then the lowest column, then the lowest row, then the larger width.
3. The footprint is 0.78 of that rectangle, centered on it, at the city turn. U runs along the yaw, which is the spot's `StretchX` side. As for single blocks, `Width` gives the longer side (divided by `HintKinds.BlockWidth`) and the two stretches are at most 1, because the culling box reads `Width` alone.
4. Test the corners and the middles of the sides, and points at most half a square apart between them, with the parent hex of the cell under each and with `HintPlacement.IsWaterAt`. While one fails, multiply the footprint by 0.9. This is needed in about one group in 500, for the reason under Facts. The middle of an even-sized rectangle is a corner of four squares, which no test of one square covers, so stop at a quarter of the start size. If it still fails there, use the place and footprint of the group's tallest single block, which has passed these tests.

The middle needs no test of its own: every square under the block is a clear square, whose middle is outside the circle. A corner may reach into the circle by up to 0.71 of a square, as a single block's corner does today.

### Fitting a Heap

- **Place:** the middle of the largest rectangle of the group's block and ruin squares, by the same tie rules. A ruin that lies in its cell's own middle, because the cell has no clear square, is not on a tested square: use the ruin's own point and a size of one square when the group has nothing else.
- **Width:** 0.78 of the rectangle's longer side, times a spread from 1.0 to 1.5 by hash. Shape and squash come from the hash as in `HintPlacement.ShapeHeap`. Its turn is its own. Reuse that code by passing the spread range and the hash text, and prove that the unmerged heaps do not change.
- **Narrowing:** test the eight outline points of `HintFootprint` for `HintKind.Rubble`, with `HintPlacement.IsDry` and with the parent hex of the cell under each point. While a test fails, multiply the width by 0.9, down to a quarter of the start width.
- **Height:** the build's rule (size by hash, step of the group's highest level, rise and half of the spread), times `sqrt(n)`, or times `n` when `n` is under 1, where `n` is the final width divided by 0.78 of a square and by the spread, which is the number of squares that the heap spans. It stays under 0.75 units.

Share the hex test of blocks and heaps with `UrbanSpots.LeavesItsHex` where you can. Do not copy it.

### Tests

`MergedGroupTests`, in the `LoadedMapsGroup` collection, on Western Europe and the global map, for every step:

- Two preparations give equal groups, and no square is in two groups.
- Every city hex with a block has a built group.
- Points on every block's corners and sides are dry and in the block's hex, and none is nearer to the hex's middle than `FreeRadius` less 0.71 of a square.
- Every square whose middle lies under a block is a clear square. That keeps blocks off cells with a city name, an airport or a seaport. Do not test the cell under each corner: a square's corner may lie in a neighboring cell today too.
- All blocks of a hex have its city turn, and none overlap.
- Heaps have their middle on land. Their outline is in their hex and dry, except a heap already at the least width. Print the number of those, and expect under 2% of heaps.
- No heap is higher than 1.6 times its width, and none is 0.75 units high or more.
- A hex with heaps only shows one once it has lost a city that shows a heap at step 1. Check every such hex on both maps over every loss count.
- A hand-made case with negative squares proves the floor rule, and an L shape proves the rectangle.
- `UrbanSpotsTests`, `RubbleCoverTests` and `UrbanSquaresMapTests` pass unchanged.

**Run:** `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~MergedGroup|FullyQualifiedName~UrbanSpots|FullyQualifiedName~RubbleCover|FullyQualifiedName~UrbanSquares|FullyQualifiedName~HintPlacement|FullyQualifiedName~BattleCityUnchanged"`

## Phase 3: Choose Blocks and Heaps

### `MergedRubble`

Input: the built groups of a hex at a step, and the number of lost cities. Output: which are heaps. Replay the losses from the first:

1. For each lost cell in loss order, and each of its block squares in block order that lies in a built group, add 1 to that group's lost count and to the hex's.
2. `target` is `floor(lost * groups / blocks)`, where `blocks` counts the block squares of the built groups. Use integers.
3. If the square's group is now wholly lost and is not a heap, it becomes one.
4. Otherwise, if there are fewer heaps than `target`, the group with the largest lost share that is not a heap, and has lost something, becomes one. Ties go to the lower hash of `{hex}:merge:{step}:{column}:{row}`. Compare shares by cross-multiplying integers.

A heap is never removed. So the result depends only on the hex, step and losses, and it only grows as losses grow.

The spec's rule that a group with no standing square is a heap comes before the exact share. That is why the share can be off by more than one group.

### `MergedCities`

`Prepare(map, surface, spots)` cuts and fits everything, on the loading worker.

- `Blocks(step, hex, lost)` gives an `UrbanBlocks` with the merged blocks as `Standing` and the merged heaps as `Fallen`.
- **Keep the last answer** for each step and hex with its loss count. Lights and smoke ask for every damaged hex at five steps with each board, and replaying the losses each time would slow every turn. Only the main thread asks, after the preparation.
- **Level:** the highest level among the group's standing blocks. This is the level that a block's own height takes, and not its cell's, because half the blocks of a dense cell are low. Keep it with each block when `UrbanSpots` prepares it, and do not guess it from the height.
- **Height:** the tallest standing block times 0.7, 1.0 or 1.35 for low, medium or high. The highest is 1.296 units.
- **Look:** shade from the tallest block, `SteppedVariant` for high, and yaw from the city turn.
- **Ground:** add an `init` property to `HintSpot`, false by default, that says the model starts at the lowest ground under it. Set it on merged blocks only.

### Tests

`MergedRubbleTests` (hand-made groups) and `MergedCitiesTests` (real maps):

- No loss gives no heap. All lost gives only heaps. Everything between only adds heaps.
- One more lost city turns at most three built groups into heaps (rubble groups may add their own). A hand-made case with a single lost block gives at most one.
- On Western Europe and the global map over every loss count, for steps 2, 3 and 4: the difference between heaps and share is at most one group in at least 94% of cases and never above 4. At steps 6 and 8 it is never above 1.01. Count built groups and their block squares only. Print the numbers.
- Hexes with at least 20 built groups and 45% to 55% of their block squares lost have between 40% and 60% heaps at steps 2, 3 and 4.
- A wholly lost group is always a heap, and a wholly standing one is always a block.
- On Western Europe at every step, some wholly lost cities have a heap whose middle is in the free circle, and no merged block ever has its middle there.
- Heights follow the factors, and every block stays under 1.3 units. In the five largest cities, the mean height of high merged blocks is at least twice that of low ones.

**Run:** `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Merged|FullyQualifiedName~UrbanSpots|FullyQualifiedName~BattleCityUnchanged"`

## Phase 4: Choose Lights and Smoke

### Lights

`MergedCities.Lights(step, hex, lost)`: the tallest high merged blocks, at most `CityLightLook.MostPerHex`, ties by the hash of the group. Each stands on the middle of its block. Its pulse hash text is `{hex}:{step}:{column}:{row}:light`, and its cell is the tallest member's. Step 1 keeps `UrbanSpots.Lights`.

### Smoke

- Add a growth to `SmokePlume`, 1 by default.
- Add a form of `SmokeSources.ForBoard` that takes the step and the `MergedCities`. Step 1 gives exactly today's plumes.
- At a step above 1, the sources of a hex are its merged heaps, each with its group's place in the hex's sorted groups as its index. An index in the list of heaps would move plumes whenever a heap is added. Heaps whose middle is in the free circle give smoke only when no other heap can.
- A hex takes at most `PlumesPerHex(step)` plumes, with the step's growth.
- A hex with no merged heap at a step keeps exactly its step 1 plumes, with their places, indexes and growth of 1. That covers a lost airport, seaport or named city, and a hex whose few losses have not yet turned a group into a heap, so no plume moves there when the step changes.
- The map's limit of 300 and the order of the first plumes stay. Add the limit for each hex as an overload of `SmokeLook.Choose`, and leave the overload that battles use as it is.

### Tests

`MergedLightTests` and additions to `SmokeLookTests`:

- At most six lights, only on high merged blocks, the tallest first. A block that becomes a heap passes its light on.
- Step 1 gives the same lights and plumes as before, compared on a whole damaged board.
- Every hex that smokes at step 1 smokes at every step, and one with no merged heap at a step has its step 1 plumes there.
- One more loss does not move the plume of a heap that is still chosen.
- Battle plumes have growth 1.

**Run:** `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Merged|FullyQualifiedName~SmokeLook|FullyQualifiedName~CityLight|FullyQualifiedName~BattleCityUnchanged"`

## Phase 5: Make Room in the Hint Layer

`HintLayer.cs` has 485 lines and uses a four-part tuple as its key. This phase changes its shape and nothing that it draws.

1. Replace the tuple with `HintGroupKey(Column, Row, Kind, Variant, Step)`. Sort by the same fields in the same order, with the step last. A record struct has no order of its own, so implement `IComparable<HintGroupKey>`, or `OrderBy(key => key)` throws.
2. Move `Place` and the writing of instance colors and transforms to `HintGroupPlacer`.
3. Add the step to the key of `_spots` for blocks and rubble, and give `ShowBlocks` an optional `step` of 1. Every caller still passes nothing.
4. Keep the node name of step 1 as it is, and add the step to the name of the others.

`HintLayer.Replace` removes members by hex, which is right only while one kind has one set for each hex. With steps in the key it stays right, so check that no lookup drops the step.

**Check:** `dotnet build`, and read the diff to confirm that no visible value changed. Run `dotnet test AgentWars.Guardrails.Tests` and `BattleCityUnchangedTests`. The guardrails include a check on how long engine objects live, so keep the `GC.KeepAlive` and `using` lines with the code you move.

## Phase 6: Draw the Merged City

The steps swap at once in this phase.

1. **Loading:** in `MapLoader`, prepare `MergedCities` right after `UrbanSpots`, and hold it in `SceneContent` as `Merged`, null where `Urban` is null.
2. **A class of its own:** put the merged city of the scene in a new `CityStepView` in `AgentWars.Godot/Terrain`, which holds the `MergedCities`, the step or blend, and the hint, street, light and smoke layers. `MapScene` makes it only when the content has `Merged`, and passes calls on, so that it stays under 600 lines. `MatchMap` gets one line.
3. **New boards:** `MapScene.ShowBlocks(MapBoard)` also gives the hint layer the merged blocks of each changed hex, for every step above 1. Add `UrbanBlockChanges.LostIn(hex)` to read the count it already keeps. It is null for a hex that shows nothing, which then clears that hex at every step. `PieceCells` stays as it is, so the flat disks do not change.
4. **All steps are built with the board** and only shown or hidden by zoom. Building 16,000 blocks when the step changes would stop the picture. The merged steps add about 55% more instances on Western Europe.
5. **Ground:** `HintGroupPlacer` reads the ground over the whole footprint of a spot that starts at the lowest ground, at the corners and at points at most one street square apart between them, because a block of 8 by 8 squares can span a dip that its corners miss. The base goes to the lowest, and so does the bottom of the group's custom box. The drawn height grows by the difference from the middle, so the roof and its light stay where they belong. The relief setting comes through the same method, so it follows.
6. **Zoom:** add `MapScene.FollowCities(CameraPose pose, double viewportHeight)`, called by `MatchMap._Process` after `_scene.Follow`. It does nothing without `Merged`, or before the first board has been shown, so that the opening camera move never plays a blend. It asks `CityMergeScale.StepFor` and shows that step's groups. A group is visible when its effect is on, its kind shows at the distance, and its step is the shown one. The shown step is 1 until the first call, and stays 1 in a scene without `Merged`.
7. **Streets:** add `uniform float line_strength = 1.0` to `street_grid.gdshader` and multiply `fade` by it. The strength is `LineStrength` times the presence of step 1 (1 or 0 in this phase), so no line shows under merged blocks while the hold keeps step 2. Keep the fade by pixels at 6 and 3, which softens the far part of a tilted view. `StreetLayer` gets a method that sets it, called only by `FollowCities`. One strength for the whole map is needed because a tilted view shows larger squares at its near edge, where the fade by pixels alone would leave lines under merged blocks. The tint stays.
8. **Lights and smoke** stay on the unmerged city until Phase 8, so they will look out of place until then.

The palette, dimming, weather, effect switch and unexplored hexes already go through the groups and materials. Confirm each by reading `Repaint`, `ApplySwitches`, `Hide` and `Materials`. `Hide` must also rebuild the merged groups, whose hexes are not all in `_ground.Cells`: see how the blocks of step 1 disappear today (an empty set from `UrbanBlockChanges`) and use the same path.

**Documents:** in `doc/ux/map-surface.md`, update the two city rows of the models table, **Where a block stands** and **Streets**, and add a paragraph **Cities at a distance** with the steps, close view rule, groups, heights, fitting, lowest ground, middle, small towns and share rule. Say that battles do none of this.

**Tests:** extend `ShaderSourceTests` so that `line_strength` defaults to 1.0. Test `LostIn` in `UrbanSpotsTests`, next to the tests of the changes.

**Run:** `dotnet build`, `dotnet test AgentWars.Guardrails.Tests`, and `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Urban|FullyQualifiedName~Street|FullyQualifiedName~Merge|FullyQualifiedName~BattleCityUnchanged"`

## Phase 7: Blend Between Steps

1. Add `hint_city_world.gdshader` and `hint_rubble_world.gdshader`. They are `hint_city.gdshader` and `hint_rubble.gdshader` with `#define CITY_MERGE` before the include. Leave the old two alone, because battles use them.
2. In `hint_lined.gdshaderinc`, inside `#ifdef CITY_MERGE` only:
   - `instance uniform float presence = 1.0` and `instance uniform float leaving = 0.0`.
   - `uniform bool cross_fade = false`.
   - Without `cross_fade`, lower `VERTEX.y` by `1.0 - presence`. The models are 1 unit high, so a model sinks by its own height and the terrain hides it.
   - With `cross_fade`, keep the model in place and discard pixels by a fixed pattern of the screen position (`FRAGCOORD`) with values from 0 up to 1. The arriving step keeps the pixels below `presence`, and the leaving step (`leaving` is 1) keeps those at or above `1.0 - presence`. The two presences add up to 1, so each pixel belongs to one step, and at rest every pixel stays.
3. The hint layer takes the world materials when its scene has a merged city and the old ones otherwise. `RubbleCinderMaterial` takes its shader path. Decide it before `Build` registers the materials with the weather, haze and dimming, or the city draws without them.
4. `FollowCities` advances `CityMergeBlend` with the seconds since the last frame, read as `SmokeLayer.Follow` does, and `MotionSetting.Reduced`, and sets `cross_fade` on both world materials from the same setting. During a change both steps are visible and the nodes of both get their `presence` and `leaving`. The frame that ends a change sets the final values once, so that no node of the shown step keeps `leaving`. At rest only one step is visible and nothing is set for each frame.
5. A group that is rebuilt during a change must take the presence of its step.

**Documents:** add the blend and the reduced-motion form to **Cities at a distance**. Name the two new shaders in the Rendering part of `doc/architecture-v1.md`, next to `hint_city.gdshader`.

**Tests:** extend `ShaderSourceTests`: the old two files do not contain `CITY_MERGE`, the new two do and write the stencil mark, and `presence`, `leaving` and `cross_fade` appear in the shared file only inside the guard.

**Run:** as in Phase 6.

## Phase 8: Draw Merged Lights and Smoke

1. **Lights:** `CityLightLayer` keeps its nodes by step. `Show` takes the step, 1 by default.
   - Add `instance uniform float presence = 1.0` and `instance uniform float growth = 1.0` to `city_light_bead.gdshader` and `city_light_halo.gdshader` themselves, not to `city_light.gdshaderinc` (see **Keeping Battles Apart**). Multiply the bead and halo sizes by `growth` and the strength by `presence`.
   - Multiply the bead's lift over the roof by the growth, and the halo's width in the node's custom box too.
   - Put the height that the block is drawn with in `INSTANCE_CUSTOM.z` (on a slope, from the lowest ground under it, so take it from the same method as `HintGroupPlacer`, and write it again when the relief changes), and lower the light by `(1.0 - presence)` of it unless `steady` is on, so that it sinks with its block. At presence 1 this moves nothing, so a battle does not change.
2. **Smoke:** `SmokeLayer` keeps its nodes by step too. Add `instance uniform float presence = 1.0` to `smoke.gdshader`, and multiply the opacity by it.
   - Put the plume's growth in `INSTANCE_CUSTOM.w`, which is 0 today. Write it for every plume, battles included, where it is 1. Then multiply the offset and width by it.
   - The custom box of a node must use the largest growth of its plumes.
3. `FollowCities` passes the blend to both layers. Their fade by distance (7 to 8 hexes for lights, 12 to 16 for smoke) does not change.
4. `MapScene.ShowBlocks` gives both layers their sets for every step with each board. Keep the early return for an unchanged set, for each step.

**Documents:** update **Clearance lights** and **Cinders and smoke** in `doc/ux/map-surface.md`.

**Tests:** extend `ShaderSourceTests` for the defaults, and so that `city_light.gdshaderinc` and `weather_look.gdshaderinc` declare no instance uniform. Move any arithmetic that is more than a multiplication to `CityLightLook` or `SmokeLook`, and test it there.

**Run:** `dotnet build`, `dotnet test AgentWars.Guardrails.Tests`, and `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Light|FullyQualifiedName~Smoke|FullyQualifiedName~Merge|FullyQualifiedName~BattleCityUnchanged"`

## Phase 9: Finish the Documents

- `doc/ux/map-surface.md`: a Known Deviations entry under The Map's Own Look with the owner's choice of January 1, 2027. Then check it against every row of **Where the User's Answers Replace the Spec**: each one needs a sentence there. The entry "Urban cells are 3D blocks at every distance" stays true, so add to it. Check that the battle paragraphs still describe battles correctly.
- `doc/architecture-v1.md`: how merged steps are prepared, held and shown, and why battles use separate shaders. Leave frame times for the stage that measures them.
- `doc/how-to-play.md`: one or two sentences in the paragraph on cities.
- `doc/ux/settings.md`: the city effect also draws merged blocks and heaps.
- `AGENTS.md`: a phrase in the sentence on urban blocks.
- Search `doc/` for "6 px", "3 px", "every distance" and "at any zoom" near city text, and for file names that changed.

**Run:** `dotnet test AgentWars.Guardrails.Tests`, which checks text files and names.

## Left for the Later Stages

The implementation phases do not start the client. A build does not prove that a shader compiles, so the first start of the client must check its output for shader errors, and for "Too many instances using shader instance variables" on Western Europe with many lost cities. If that appears, raise `rendering/limits/global_shader_variables/buffer_size` in `project.godot`.

**Seeing each step.** The window height chooses the step at `view=close` on Western Europe: 2,160 gives step 2, 1,080 gives 3, 720 gives 4, 600 gives 6 and 480 gives 8. `view=closest` gives step 1. Use `--resolution`, a scratch `APPDATA`, `LOCALAPPDATA` and `matches=`, and `look=` on a large city. A sample recording shows lost cities. A window larger than the screen may be made smaller, so check the picture's size.

**To look at:**

- The close view against the same commit: the same picture, apart from street lines as they fade.
- Each step against `merge-steps.png` and `merge-steps-mixed-rubble.png`, in shape and not in color.
- A hillside city at high relief, a coast city, a lost city with a piece over it, and a small town at the widest view.
- A slow zoom over each boundary, with and without Reduce motion, and a pan at a fixed zoom on the global map.
- Merged blocks beside build panels, airport and seaport marks, and names. Blocks are now up to 1.3 units high. If a core looks too tall beside a piece, lower the high factor first.
- Merged heaps on slopes, which start at the ground under their middle as heaps do now.
- A battle's picture against the commit where this branch left `main`, at several zooms. `main` itself no longer blurs the bottom of the view, in battles too, which the user accepted as separate from this work. To compare with it, merge it first or use `effects-off=miniature` in both.

**To measure:** an observed match, because `tools.measure_busy_map` draws the map proof, which has no cities. Compare with `main`: load time, the frames when a turn changes the board, memory, and the closest and wide views. The world's two shaders now hold a `discard`, which can slow the depth pass even at rest, so compare a view full of blocks. If a changed board costs too much, first build the merged steps over the next few frames.

**To do in the final review:** retake the README and guide pictures that show cities with `python -m tools.doc_shots`.

## How the Spec's Acceptance Checks Are Covered

| Checks of the spec | Covered by |
|---|---|
| 1, 10, 11, 12 and 13 (close view, lines, blend, panning, same for every player) | Phases 1, 2, 6 and 7, then by eye |
| 2 (building width) | Phase 1, with the wider range in the table of departures |
| 3, 4, 5, 6 and 7 (skyline, outline, placement, turn, share) | Phases 2 and 3, with the departures on heaps in the middle and on the share |
| 8 and 9 (cinders, smoke, lights) | Phases 4 and 8 |
| 14 and 16 (switch, unexplored hexes, no symbols or ground color) | Phase 6, then by eye |
| 15 (battles) | `BattleCityUnchangedTests` in every phase, the shader checks, then by eye |
| 17 (colors) | Phases 6 and 7 reuse the same material code and palette |
