# Fortification Walls: Visual Spec

## Purpose

This document describes a new look for fortifications in the Godot client. The flat ticks drawn along the edges of a fortified hex become low, solid, lit walls that stand on the terrain around the hex. The wall grows in four steps, one for each fortification level.

It covers the strategic map and tactical battles.

This is a visual spec. It says what the player should see. It does not say which scenes, nodes, or classes to change. A code-level spec will be written from this one.

This document builds on `2026-12-26-strategic-map-hovering-pieces-visual-spec.md` and `2026-12-27-strategic-map-weather-effects-visual-spec.md`. Read both first. The words piece, build panel, model, `R`, and `E` mean the same here as they do there.

## How To Read This Document

Read the whole document before changing anything. Then open every image under Supporting Media and keep them open while you work. When the text and an image seem to disagree, the text wins, and you should say so in your summary.

Three rules apply everywhere:

- **Only the look changes.** Which hexes and battle cells are fortified, how the level is worked out, who controls them, and what fortifications do in play all stay exactly as they are today. A wall is drawn exactly where ticks are drawn today, and hidden exactly where ticks are hidden today.
- **Walls replace ticks.** Once walls are drawn, the ticks are not drawn anywhere on the map. Do not show both.
- **Sizes are relative.** Sizes are multiples of `R`, the piece radius, or shares of the hex edge. On a battle map, use the battle map's own piece radius and battle hex edge.

## Supporting Media

All paths are relative to this file. The media folder is `2026-12-29-fortification-walls-media/`.

| File | What It Shows |
|---|---|
| `levels-1-to-4.png` | Four neighboring hexes at levels 1, 2, 3, and 4, labeled. Start here. |
| `levels-rotated.png` | The same four hexes with the camera rotated an eighth of a turn. |
| `wall-anatomy.png` | Top views and side views of each level, with dimensions. |
| `walls-seven-hexes.png` | Walls among pieces and build panels at a close playing zoom. |
| `walls-medium.png` | Medium zoom. |
| `walls-whole-map.png` | Whole-map zoom. Fortified hexes still stand out. Levels cannot be told apart, and that is accepted. |
| `no-walls-seven-hexes.png` | The same view as `walls-seven-hexes.png` with no fortifications, for comparison. |
| `reference/three-js-fortification-study.js` | The mockup source for the walls. |

The interactive mockup is at https://claude.ai/artifact/Jf1b54GkkNQsKGvwrszBaD. It needs the project owner's sign-in. Choose "Forts: bastions, then walls (chosen)". The other two fort options were rejected.

The mockup is three.js, not Godot. Use it for shapes and numbers only, and do not port its structure. In the reference file, read the block commented "Bastions, then walls", and the functions `wallRun` and `outline`. Ignore the "Fill-in segments" and "Stacked courses" blocks.

The images come from a mockup. Its terrain, fonts, and lighting are approximations. The mockup has no battle map, so there is no battle image.

The mockup differs from this document in three ways. In each, follow this document:

- In the mockup's weather modes, snow settles on wall caps and fog dims walls. This document says neither should happen.
- The mockup draws wall sides at 80% of the side color's brightness. This document asks for the side color. A slightly darker side is acceptable if it helps the wall separate from the hex border.
- Every cell in the mockup has six corners.

## Terms

- **Fortification level:** a whole number from 1 to 4 for a fortified strategic hex. It is the number of ticks per edge that the build draws today: 1 when 1 to 25% of the hex's intact city cells are fortified, 2 at 26 to 50%, 3 at 51 to 75%, and 4 at 76 to 100%. Use the build's existing calculation. Do not write a new one.
- **Bastion:** a short, thick, bent piece of wall that wraps one corner of a hex.
- **Arm:** one of the two straight parts of a bastion. Each arm runs along one hex edge, starting at the corner.
- **Curtain wall:** the thinner wall that runs all the way around the hex and joins the bastions.
- **Cap:** the flat top face of a bastion or curtain wall.
- **Wall line:** the path that walls and bastions follow. It is a smaller copy of the hex outline, inside the hex.
- **Controller:** the side that controls the hex, as the game already defines it.

## The Four Levels

See `levels-1-to-4.png` and `wall-anatomy.png`.

| Level | What Is Drawn | What Changed From The Level Below |
|---|---|---|
| 1 | Six low bastions, one at each corner. Nothing between them. | Bastions appear. |
| 2 | Six low bastions joined by a low curtain wall. | The wall closes. |
| 3 | Six tall, wide bastions joined by the same low curtain wall. | The bastions become taller, wider, and longer. |
| 4 | Six tall, wide bastions joined by a tall curtain wall. | The curtain wall becomes taller. |

Each step changes the outline of the wall, not only its height, so the player can tell the levels apart without comparing heights closely:

- Level 1 is open. The others are closed.
- Level 2 is a closed wall with small bumps at the corners.
- Level 3 has corners that stand well above the wall, like towers.
- Level 4 has a wall nearly as high as its corners.

A hex with no fortified cells has no wall.

## Dimensions

| Part | Level | Height Above Terrain | Width | Length |
|---|---|---|---|---|
| Bastion | 1 and 2 | `0.24 R` | `0.20 R` | Each arm is 0.15 of one edge of the wall line |
| Bastion | 3 and 4 | `0.46 R` | `0.32 R` | Each arm is 0.19 of one edge of the wall line |
| Curtain wall | 2 and 3 | `0.15 R` | `0.10 R` | The whole wall line |
| Curtain wall | 4 | `0.34 R` | `0.10 R` | The whole wall line |

A bastion is always taller than the curtain wall beside it.

Heights are measured from the terrain directly under each point of the wall, after relief exaggeration. Arm lengths are shares of an edge, not multiples of `R`, so they stay in proportion on cells of different sizes.

Put each number in a named constant.

## Shape And Placement

### The Wall Line

- The wall line is the hex outline scaled toward the hex center to 0.90 of its size. Each corner of the wall line is 0.90 of the way from the hex center to the matching hex corner.
- Bastions and the curtain wall are centered on the wall line. Half of their width is inside it and half is outside.
- The hex border, with its side color, stays visible on the ground outside the wall.
- Two neighboring fortified hexes each have their own wall, inside their own border. The two walls run side by side with the border between them. Do not merge them.
- Map cells are not perfectly regular. Build the wall line from the real corners of each cell, not from an ideal hexagon.
- A few cells on the global map have five corners. Such a cell gets five bastions and a five-sided curtain wall. Everything else is the same. Wherever this document says six, read it as one per corner.

### Bastions

- A bastion is one solid bent piece with a rectangular cross-section. It follows the wall line around a corner, with one arm along each of the two edges that meet there.
- The outside and inside corners of the bend are sharp, not rounded.
- The ends of the arms are flat and vertical.
- All six bastions of a hex are the same size.

### Curtain Wall

- The curtain wall is a solid wall with a rectangular cross-section that follows the whole wall line as a closed loop.
- It passes through the bastions. Where they overlap, the bastion is wider and taller and hides it.
- It has no gates, gaps, or crenellations.

Only the look is required. The bastions and curtain wall of a hex do not have to be separate objects, and all the walls on the map may share geometry.

### Following The Terrain

- Walls follow the height of the terrain along their length, so a wall on a hillside rises and falls with the hill. In the mockup the wall line is sampled at eight points along each edge, plus the corners.
- A cap is level from side to side across the width of the wall, and slopes along its length with the terrain.
- Walls start below the terrain surface, so no gap shows under them on a slope.
- On steep terrain the wall looks jagged. That is accepted. See the level 3 hex in `levels-1-to-4.png`.
- On a hex that is partly water, the wall crosses the water at the water surface height.

### Walls Do Not Turn

Walls are fixed to the hex. They do not turn to face the camera. See `levels-rotated.png`.

## Colors And Material

- **Sides of walls and bastions:** the controller's side color, the same color the ticks use today. Use the tick colors the build already has for the special cases: the Neutral color for a hex Neutral holds, and the unknown-controller gray when this seat does not know the controller.
- **Caps:** cream `#EFE6CF`, on every bastion and every curtain wall. The cream caps are what make the wall stand out from the hex border, which has the same side color.
- **Material:** matte painted, the same as the pieces. Lit by the scene. Sides are visibly darker than caps.
- **Shadows:** walls cast and receive ordinary sun shadows. They have no soft ground shadow like the pieces have.
- When the controller of a hex changes, the wall changes color with it.

## When Walls Are Shown

Walls follow the rules the ticks follow today:

- A hex shows a wall when it has at least one fortified cell and the ticks would be drawn.
- An unexplored hex shows no wall.
- Wherever the ticks are hidden today, such as while the key that hides the terrain fill is held, walls are hidden too.
- When the fortification level of a hex changes, the wall changes to the new level at once. No transition is required.
- When the last fortified cell is lost, the wall disappears.

The fortified count in the hex tooltip is unchanged. It remains the way to read the exact number.

## Tactical Battles

The owner asked for the strategic map and battles to match.

- Today, each fortified battle cell shows the full set of ticks on every edge. In the same way, each fortified battle cell gets the full **level 4** wall around that cell.
- A battle cell that is not fortified has no wall. There are no levels 1 to 3 in a battle.
- Sizes use the battle map's own `R` and battle hex edge, with the same numbers as in Dimensions.
- The side color is the one the battle's ticks use today for that cell.
- When a cell loses its fortification during a battle, its wall disappears at once.
- Everything else in this document applies in the same way.

## Working With Other Map Elements

- **Pieces.** A piece hovers `1.6 R` above the terrain. The tallest wall part is `0.46 R`. Pieces are always well above walls.
- **Build panels.** A build panel stands `1.5 R` from the hex center, inside the wall, and does not touch it at any camera rotation. A panel must not be hidden by the wall in front of it. With the camera looking down at about 52 degrees from horizontal, as in the mockup, it is not. If the game's camera is flatter and a wall does cover part of a panel, the panel is drawn in full and you should list the case in your summary.
- **Ground shadows, borders, roads, city marks, and other things drawn on the ground.** Unchanged. Walls stand on top of them.
- **Order lines, range outlines, and highlights.** Unchanged. If one of them is hidden by a wall where it used to be visible, list it in your summary.
- **Depth.** Walls are ordinary solid objects. Terrain and other models in front of a wall hide it, and it hides what is behind it.
- **Clicks.** Walls never take or block a click or a hover. A click on a wall acts on the hex beneath it, as a click on a tick does today.
- **Zoom.** Walls have a fixed world size and get smaller on screen as the camera zooms out, like pieces. There is no separate zoomed-out drawing and no minimum on-screen size.
- **Weather.** Walls are models, so they take the wet and snow treatments from the weather spec, with one exception: caps stay cream and take no snow, so the wall keeps its outline in a snow hex. Cloud decks hang above walls. Draw walls as if the cloud were not there, like build panels. Both points add to what the weather spec says, so the weather drawing needs a small change for walls.
- **Terrain legend.** The legend's Fortified chip shows ticks today. Change it to a small flat drawing of a level 4 wall seen from above, in the same color the chip uses today.

## Documents To Update

The build's own documents describe ticks. When walls replace them, update these in the same change. This list comes from a search of the build's `doc/` folder on the day this was written. Search again for "tick" and "fortif" before you finish.

- `doc/ux/map-surface.md`: the Fortification Ticks section, the list of what an unexplored hex hides, the note that ticks stay on hex edges at the close view, and the weather text, which should mention that wall caps take no snow and walls are not dimmed by cloud.
- `doc/ux/terrain-legend.md`: the Fortified chip.
- `doc/ux/input-map.md`: the line about what the terrain-fill hold hides in a battle.
- `doc/how-to-play.md`: the sentence that says fortified cells show as ticks, and its picture `media/fortification-map.png`.
- `doc/combat-rules-v4.md`: the visibility line that mentions fortification ticks.

## What Must Not Change

- Which hexes and battle cells are fortified, and their counts.
- How the level is worked out from the count.
- Everything fortifications do in the rules.
- Tooltip text, report text, and the build popup.
- The colors used for each controller, for Neutral, and for an unknown controller.
- Pieces, build panels, weather effects, and terrain.

## Acceptance Checks

Check each of these in the running game. Compare with the named image.

1. A level 1 hex shows six low corner bastions and nothing between them. (`levels-1-to-4.png`)
2. A level 2 hex shows the same bastions joined by a low wall all the way around.
3. A level 3 hex shows bastions that are clearly taller and wider than at level 2, with the same low wall.
4. A level 4 hex shows the tall bastions with a wall nearly as tall.
5. At a close zoom, a player can tell all four levels apart at a glance.
6. Every cap is cream. Every side is the controller's color.
7. The hex border is visible outside the wall.
8. Two neighboring fortified hexes show two separate walls.
9. A wall on a hillside follows the hill with no gap beneath it.
10. No ticks are drawn anywhere.
11. A hex with no fortified cells has no wall. An unexplored fortified hex has no wall.
12. A hex held by Neutral, and a hex whose controller is unknown, use the same colors their ticks used.
13. Walls disappear wherever ticks used to disappear, and return when ticks would have returned.
14. After the camera rotates, walls have stayed fixed to their hexes. (`levels-rotated.png`)
15. Pieces and build panels on a fortified hex are fully visible. (`walls-seven-hexes.png`)
16. Clicking a wall acts on the hex.
17. When a siege or an attack strips fortifications, the wall steps down a level or disappears on the same update that the count changes.
18. At whole-map zoom, fortified hexes can be picked out. (`walls-whole-map.png`)
19. In a battle, each fortified cell has a full level 4 wall, and losing the fortification removes it.
20. In a snow hex, caps are still cream.
21. The legend's Fortified chip shows a wall, not ticks.
22. On the global map, a fortified five-cornered cell has five bastions and a closed five-sided wall.
23. The build's documents no longer describe ticks.

## Assumptions To Confirm

These choices were made while writing this document and were not all discussed. Confirm or change them when writing the code-level spec.

- **Four levels.** The owner recalled six. The reference game and the Godot documents both describe four, taken from the ticks per edge. This document uses four.
- **"Parity" in battles means a level 4 wall on each fortified cell.** That matches the four ticks a fortified battle cell shows today. If battle cells are too small for the full wall to look right, scale the widths down before changing the design.
- **Bulkier level 3 bastions are wider, taller, and longer.** The owner asked for bulkier and assumed wider. All three were increased because that read best in the mockup. The widest part stays inside the hex border.
- **Caps take no snow, and walls ignore fog.** Both keep the wall readable in bad weather. Cream on white snow is still low in contrast, so in a snow hex the wall reads mostly by its colored sides.
- **Walls are hidden wherever ticks are hidden.** This includes the hold that hides the terrain fill.
- **No level is readable at whole-map zoom.** Only "fortified or not" is. The tooltip carries the exact count.
- **The legend chip changes.** The owner did not ask for this. It is included so the legend matches the map.
- **Facts about today's ticks** come from the reference game's and the Godot build's documents, not from reading the Godot code. Check them against the build.

## Value Reference

| Item | Value |
|---|---|
| Wall line | 0.90 of the hex outline, scaled toward the center |
| Low bastion (levels 1 and 2) | `0.24 R` high, `0.20 R` wide, arms 0.15 of the edge |
| Tall bastion (levels 3 and 4) | `0.46 R` high, `0.32 R` wide, arms 0.19 of the edge |
| Low curtain wall (levels 2 and 3) | `0.15 R` high, `0.10 R` wide |
| Tall curtain wall (level 4) | `0.34 R` high, `0.10 R` wide |
| Cap color | `#EFE6CF` |
| Side color | The controller's side color, or the build's Neutral and unknown-controller tick colors |
| Battle cells | Level 4 wall on each fortified cell |
