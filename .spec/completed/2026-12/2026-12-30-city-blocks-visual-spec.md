# City Blocks Visual Spec

## Purpose

Urban blocks on the map read as rocks or crystals instead of a city. This spec changes four things so that they read as built-up land:

1. Every block in a strategic hex faces the same way.
2. A fine street grid of dark charcoal lines is painted on the ground of every urban cell, lined up with the blocks.
3. The street grid stays when a block becomes rubble, so rubble reads as a former city.
4. The tallest blocks carry a slowly pulsing clearance light in the controller's colour.

Two smaller changes support those four: blocks become slightly rectangular with a warmer concrete colour, and high blocks get a stepped top.

The owner reviewed the mockup on December 30, 2026 and approved all of it, including a separate turn for each city hex, with one change: street lines are dark instead of pale. After seeing dark charcoal lines, the owner asked for them a little brighter. This version has the final dark charcoal.

This is a visual spec. It says what the player sees and gives the sizes. It does not say how to structure the code. The owner will write the code-level spec from it.

## How To Read This Spec

- "Must" marks a requirement. "Should" marks a default that may be tuned by eye.
- Lengths are in map units, the same units `UrbanSlots` and `UrbanHeights` use today. Where a size depends on the map, it is given as a share of the cell spacing.
- The mockup images come from a three.js study, not from the game. Where a mockup and this text differ, the text wins. The differences are listed under Mockup Differences.
- The current behaviour described here was read from `doc/ux/map-surface.md` and `AgentWars.Presentation/Board/UrbanSlots.cs` on December 30, 2026. Check both again before coding.

## Supporting Media

All files are in `2026-12-30-city-blocks-media/`.

| File | Shows |
| --- | --- |
| `current-look-close.png` | Today's look in the mockup: gray square blocks, each turned its own way. |
| `proposed-look-close.png` | The same view with shared turn, street grid, stepped high blocks, and lights. |
| `current-look-seven-hexes.png` | Today's look at about seven hexes across. |
| `proposed-look-seven-hexes.png` | The proposed look at about seven hexes across. |
| `rubble-keeps-street-grid.png` | A partly destroyed city. Rubble heaps sit on the same street grid as the standing blocks. |
| `proposed-look-rotated.png` | The proposed look after the camera is rotated. The grid and blocks stay fixed to the ground. |
| `proposed-look-medium.png` | Medium zoom. No lights show. The mockup still draws the grid here. The game must have faded it out by this distance. |
| `proposed-look-whole-map.png` | Whole map. Cities are small pale clusters. |
| `reference/three-js-city-study.js` | The mockup source, for the exact numbers it used. Not code to port. |

The interactive mockup is at https://claude.ai/artifact/UqCuByhuXEMy5h33ZGnxdM. Use the "Cities" buttons to switch between the current and proposed looks.

## Terms

| Term | Meaning |
| --- | --- |
| Strategic hex | One hex of the strategic map. |
| Urban cell | A tactical cell inside a strategic hex that was urban at the start of the match. It is either standing or lost. |
| Block | The box drawn on a standing urban cell. |
| Heap | The rubble drawn on a lost urban cell. |
| Level | The low, medium, or high density of a block, from `HintLevels`. |
| Cell spacing | The distance between the middles of two neighbouring tactical cells. |
| City turn | The one compass angle that all blocks and the street grid of a strategic hex share. |
| Street grid | The fine dark charcoal lines painted on the ground of urban cells. |
| Paved tint | The faint pale wash painted on the ground of urban cells under the street grid. |
| Clearance light | The small pulsing light on top of a tall block. |

## What Stays The Same

The following must not change:

- One block per standing urban cell, at most 24 per strategic hex, at every distance.
- Which of the 13 slots a block takes, and every rule that picks it: the turned rings, the border-cell rule, clearance from water and from the hex's piece circle, the 0.02 gap, and the fallback to the cell middle.
- Block width by level (0.24, 0.28, 0.34 with the 0.85, 1.0, 1.2 factors) and the `NearShare` limit of 0.76.
- The height bands in `UrbanHeights` and how `HintLevels` assigns levels.
- Side faces at 50% of the top colour, and the thin edge lines with their fade by on-screen size.
- No block or heap on a cell that carries a city name, airport, or seaport disk. No block or heap on water.
- Blocks, heaps, and everything added here cast no shadow, take no click, and show only on explored hexes.
- The "Urban blocks and rubble" switch. It must also hide the street grid, the paved tint, and the lights.
- The heap shapes and the heap colour `#907466`.

The scattered slot positions stay on purpose. They were chosen on December 29 to break up the regular pattern of cell middles. The shared turn and the street grid supply the order, so the positions do not need to.

## City Turn

1. Each strategic hex with urban cells must have one city turn.
2. The city turn must be picked by a hash of the strategic hex id from four values: 24 degrees west of north, 11 degrees west of north, 9 degrees east of north, and 21 degrees east of north. The same hex must always get the same turn.
3. Every block in the hex must be turned to the city turn. This replaces the six per-block turns that `UrbanSlots` tries today.
4. The overlap test must still run. With one turn there is only the slot to choose, so test each candidate slot at the city turn. The fallback is the cell middle at the city turn, not `LatticeTurn`.
5. Heaps keep their own random turns and tilts. Disorder against an orderly grid is what makes them read as ruins.

The four values are slightly off north so that the city never lines up with hex edges, which run at multiples of 30 degrees on most of the map.

The hash must use only the hex id. It must not use the match seed or any random source, so every player in a multiplayer match and every reload sees the same turn. The same applies to every other hash in this spec.

A city that spans two strategic hexes will have two turns, and its two grids will not line up at the hex border. That is accepted. The owner approved a separate turn for each hex.

## Block Shape And Colour

These are supporting changes. The owner approved them on December 30.

1. A block's footprint should be a rectangle. The long side is today's width for that block. The short side is 0.6 to 1.0 of the long side, picked by a hash of the cell.
2. The long side runs along the city turn for about half the blocks and across it for the rest, picked by a hash of the cell. The footprint is never larger than today's square, so the overlap and clearance results stay valid.
3. A high block should have a stepped top. The lower part is the full footprint for the bottom 72% of the block's height. The upper part is 62% of the footprint in each direction, centred, for the top 28%. The total height is unchanged and stays inside the high band.
4. Low and medium blocks stay plain boxes.
5. The top colour should be a warm concrete, `#CFC8BA`, varied by plus or minus 8% in brightness per block by a hash of the cell. Sides stay at 50% of the top. This moves blocks away from the gray of rock and mountain terrain.

## Street Grid

### Where It Is Drawn

1. The street grid and paved tint must be drawn on every urban cell of the strategic hex, standing or lost. This includes cells that carry a city name, airport, or seaport disk.
2. They must be clipped to the outline of each urban cell. Use the cell's real outline, which is a pentagon for a few cells and is rarely a perfect hexagon. Cells that were never urban get nothing, so the grid shows the true outline of the city.
3. They must not be drawn on water. Clip them at the shoreline the same way blocks are kept off water.
4. They are drawn under the piece free circle as well. Pieces hover, so the ground below them is visible.

### Layout

1. The grid is one square grid per strategic hex. It is anchored at the middle of the strategic hex and turned to the city turn. Because it is one grid for the whole hex, lines continue straight from one urban cell into the next.
2. Line spacing must be 0.5 of the cell spacing in both directions. The mockup used 0.31 units with a cell spacing of 0.62.
3. Line width should be 0.045 of the cell spacing. The mockup used 0.028 units. While a line is visible it must never be drawn thinner than 1 pixel on screen.
4. Lines follow the terrain surface and sit just above it, so they never sink into slopes. The mockup lifted them 0.045 units. They must follow the terrain at every relief exaggeration setting.
5. Blocks are not moved to fit the grid. A line may pass under a block. That is expected and reads correctly, as the images show.
6. The set of urban cells never changes during a match, so the grid and tint for a hex never change either. Only the relief exaggeration setting and the "Urban blocks and rubble" switch affect them.

### Colour

1. Line colour must be a dark charcoal: `#3A3C40` at 85% opacity. The owner asked for black or close to it so that the lines stand out against the landscape, then asked for it a little brighter than the first dark charcoal value, `#1C1D1F`.
2. The paved tint should be `#D9D3C6` at 32% opacity over the whole urban cell. It gives the dark lines a pale ground to sit on over forest and other dark terrain, and it gives the city a visible footprint at distances where the lines have faded.
3. Both are flat colour. They take no lighting and cast no shadow.

### Draw Order

1. The tint and then the lines are drawn over the terrain and over the control colour wash of the hex.
2. Hex border lines, fortification walls, order lines, selection and move highlights, blocks, heaps, disks, and pieces are all drawn over them.
3. The ground shadows of hovering pieces darken them the same way they darken terrain.

### By Distance

1. Lines must fade out as the view pulls back, so they never turn into shimmer or merge into a dark smudge. They should be at full opacity when the line spacing is 6 pixels or more on screen and gone at 3 pixels, with a straight fade between.
2. The paved tint stays at every distance.

### With Weather

The tint is ground paint. The wet and snow treatments cover it the same way they cover the terrain beneath. The lines are drawn over the wet and snow treatments at full strength, so a city under snow shows dark streets on white ground. Cloud decks pass over both as they pass over terrain.

## Rubble

1. When an urban cell is lost, its block is replaced by a heap as today. Its street grid and paved tint must stay exactly as they were.
2. The heap is drawn over the grid.
3. Cells that start the match as rubble count as urban cells and get the grid and tint from the first turn.
4. A lost cell never carries a clearance light.

See `rubble-keeps-street-grid.png`.

## Clearance Lights

### Which Blocks

1. Only standing blocks at the high level may carry a light.
2. At most three blocks per strategic hex carry one. Pick the three tallest high blocks. Break ties by a hash of the cell.
3. When a lit block is lost, its light is removed. The pick is made again from the blocks still standing, so another high block may gain a light.
4. A hex with no high block has no lights. Small towns stay dark. That is intended: the lights mark major cities.

### Look

1. A light is a small bright bead on the middle of the block's top, with a soft round halo around it that always faces the camera.
2. The bead should be 0.08 units across and sit 0.045 units above the roof.
3. The halo should be 0.20 units across at its dimmest and 0.46 units at its brightest.
4. The colour must be the colour of the side that controls the strategic hex, brightened so that it glows against the roof: keep the side colour's hue and raise its lightness to about 50%. The mockup used `#19B3A4` for the teal side (`#115E59`) and `#EE2F86` for the magenta side (`#9D174D`). When control changes, the colour changes with it.
5. Lights are not shaded by the sun, cast no shadow, and take no click. They are drawn in depth order with the map, so a piece or a taller block in front hides them.

### Pulse

1. Lights must pulse. Each light pulses on its own clock. The period is between 4 and 6 seconds, picked by a hash of the cell. The starting point in the cycle is also picked by a hash of the cell, so lights never blink together.
2. Brightness follows `0.12 + 0.88 * w * w`, where `w = 0.5 - 0.5 * cos(2 * pi * (t / period + phase))`. The light never goes fully dark. The halo size follows brightness between its two sizes.
3. With "Reduce motion" on, lights must be steady at 70% brightness.

### By Distance

1. Lights must show at full strength when the view is seven hexes across or fewer, and must be gone by about eight hexes across. This is the same range in which falling rain and snow animate.
2. Beyond that range no light is drawn, steady or not.

## Battles

Battles were not mocked up. These rules follow from the strategic rules and the owner's standing preference for strategic and tactical parity.

1. All six blocks of every `BattleCityCluster` in a battle must share one turn: the city turn of the strategic hex being fought over. This replaces the per-cell hash turn.
2. Every urban battle cell, standing or lost, gets the street grid and paved tint, clipped to the cell. The grid is one grid for the battle map, anchored at the map middle and turned to the city turn.
3. Line spacing in battles should be 0.2 of the battle cell spacing, with the same pixel fade rule.
4. Battle lights are left out of this spec. See Assumptions To Confirm.

## Mockup Differences

- The mockup invents its own towns and urban cells. Their positions and counts are not the game's.
- The mockup uses a looser rule for levels (three neighbours, not four) so that its small towns show high blocks. Keep `HintLevels` as it is.
- The "current look" in the mockup is an imitation of the build: gray `#9A9A97` squares with per-block turns. It is there for comparison only.
- The mockup keeps blocks 1.45 units from the hex middle. The game's piece free circle rule stays as it is.
- The mockup does not draw city name, airport, or seaport disks.
- The mockup does not fade the street grid by distance. The game must, by the pixel rule under Street Grid.
- The mockup clips the grid to perfect hexagons. The game clips to real cell outlines.

## Acceptance Checks

1. In any strategic hex with two or more blocks, all block edges are parallel or at right angles to each other.
2. Two neighbouring city hexes may have different city turns. The same hex has the same turn after a reload.
3. No two blocks overlap, and no block sits on water or inside the piece free circle.
4. Every urban cell shows grid lines at close zoom, including lost cells and cells with a city name, airport, or seaport disk. No non-urban cell shows any.
5. Grid lines run straight across the boundary between two neighbouring urban cells.
6. Grid lines are parallel to block edges.
7. After a block is destroyed, the grid under the new heap is unchanged.
8. Grid lines are dark charcoal at close zoom, invisible at whole-map zoom, and the paved tint is still visible at whole-map zoom.
9. No grid line or tint is drawn on water.
10. No hex shows more than three lights. Only high blocks carry one.
11. Lights visibly pulse, each taking 4 to 6 seconds per cycle. Lights in one city do not pulse together, and no light goes fully dark.
12. A captured city's lights take the new controller's colour.
13. Lights are absent when the view is nine hexes across or more.
14. With "Reduce motion" on, lights are steady.
15. With "Urban blocks and rubble" off, there are no blocks, heaps, grid lines, tint, or lights.
16. Unexplored hexes show none of these.
17. Total height of a stepped high block equals the height `UrbanHeights` gives it.
18. In a battle on an urban hex, all cluster blocks are parallel and urban cells show the grid.
19. Hex borders, walls, order lines, and highlights are never hidden by grid lines.
20. Two players in the same match see the same turns, footprints, and lit blocks.
21. Changing the relief exaggeration setting leaves no grid line floating above or buried in the terrain.
22. Under snow, street lines are still visible.

## Assumptions To Confirm

1. **Block colour today.** The current base colour of blocks was not found in the code read. If it is already a warm tone close to `#CFC8BA`, keep it.
2. **Neutral and unknown controllers.** Lights on a hex with no controlling side are assumed to use the Neutral colour, brightened the same way.
3. **Lights under fog.** Lights sit below the rain and snow cloud deck and are dimmed by it. That is assumed to be acceptable.
4. **Battle lights.** Whether battle cells carry levels was not checked, so battles get no lights in this spec.
5. **Battle grid spacing.** The value 0.2 of the battle cell spacing was not mocked up. Tune it by eye so that a battle cell shows about five streets across.
6. **Streets over snow.** Lines are assumed to stay at full strength over the snow and wet treatments.
7. **Explored hexes not in view.** The grid, tint, blocks, and heaps are assumed to follow whatever rule blocks follow today for hexes that are explored but not currently seen. Lights are assumed to show only where the controller is currently known.

## Documents To Update

When this is built, update in the same change:

- `doc/ux/map-surface.md`: the urban block, rubble, and battle cluster descriptions, and the list of what the "Urban blocks and rubble" switch hides.
- Any settings document that describes the "Urban blocks and rubble" switch or "Reduce motion".

## Value Reference

| Item | Value |
| --- | --- |
| City turn choices | 24 and 11 degrees west of north, 9 and 21 degrees east of north |
| Footprint short side | 0.6 to 1.0 of the long side |
| Stepped top | Starts at 72% of height, 62% of footprint each way |
| Block top colour | `#CFC8BA`, plus or minus 8% |
| Block side colour | 50% of top (unchanged) |
| Grid spacing | 0.5 of cell spacing (battles: 0.2 of battle cell spacing) |
| Grid line width | 0.045 of cell spacing, never under 1 px while visible |
| Grid line colour | `#3A3C40` at 85% opacity |
| Paved tint | `#D9D3C6` at 32% opacity |
| Grid fade | Full at 6 px line spacing, gone at 3 px |
| Lights per hex | Up to 3, tallest high blocks |
| Light bead | 0.08 units across, 0.045 above the roof |
| Light halo | 0.20 to 0.46 units across |
| Light colour | Side hue at about 50% lightness |
| Light colours in mockup | Teal `#19B3A4`, magenta `#EE2F86` |
| Pulse period | 4 to 6 seconds, random start |
| Pulse brightness | `0.12 + 0.88 * w * w` |
| Reduce motion | Steady at 70% |
| Light range | Full at 7 hexes across or fewer, gone by about 8 |
