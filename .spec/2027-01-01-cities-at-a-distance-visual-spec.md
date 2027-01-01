# Cities At A Distance Visual Spec

## Purpose

Cities look right close up. When the view pulls back they look like barnacles: a crust of small, same-sized cubes. See `build-screenshot-far.png`.

This spec says what a city on the strategic map should look like as the view pulls back. The answer is to merge: each group of neighbouring blocks is shown as one larger block, so a city always looks like a set of buildings of a readable size, with a clear skyline. Rubble merges the same way. The close view does not change, and battles do not change.

The owner chose this direction on January 1, 2027, after rejecting an earlier version that flattened distant cities into pale areas. That version is gone from this file.

This is a visual spec. It says what the player sees. It does not say how to build it. The owner will write the code-level spec from it.

## How To Read This Spec

- "Must" marks a requirement. "Should" marks a default that may be tuned by eye.
- The current behaviour described here was read from `doc/ux/map-surface.md` in the build on January 1, 2027. Check it again before coding.
- The mockup images come from a three.js study, not from the game. Where a mockup and this text differ, the text wins. The differences are listed under Mockup Differences.
- **Colours come from the build, not from this spec.** The owner likes the colours the game uses today. Wherever a colour in a mockup image or in this text differs from the colour the build uses for the same thing, use the build's colour. This covers blocks, roofs and sides, heaps, cinders, smoke, lights, street lines, tint, and every palette. The mockups are a guide to shape, size, and behaviour only.
- This spec changes one rule in the December 30 city blocks spec: the distance at which street lines fade. Everything else in that spec stands.

## Supporting Media

All files are in `2027-01-01-cities-at-a-distance-media/`. "Current" images imitate the build as it is today. "Proposed" images show this spec.

| File | Shows |
| --- | --- |
| `build-screenshot-far.png` | The owner's screenshot of the problem in the build. |
| `build-screenshot-close.png` | The owner's screenshot of the close view, which is good and must not change. |
| `build-screenshot-mixed-rubble.png` | The owner's screenshot of a city with standing blocks and rubble mixed, with cinders and smoke. This is the look that merged rubble must keep. |
| `merge-steps.png` | One city at one camera position, drawn at each of the four merge steps. Start here. |
| `merge-steps-mixed-rubble.png` | A city with blocks and rubble mixed, at each of the four merge steps. The share of rubble stays about the same. |
| `far-view-current.png` | The mockup's imitation of the problem, at about seven hexes across. |
| `far-view-proposed.png` | The same view with this spec: blocks merged 2 by 2. |
| `middle-distance-current.png` | About five hexes across, today. |
| `middle-distance-proposed.png` | The same view with this spec. Squares are just over 15 px, so blocks are not merged yet and the street lines have nearly faded. |
| `close-view-current.png` | About three hexes across, today. |
| `close-view-proposed.png` | The same view with this spec. It is identical, pixel for pixel. |
| `wide-view-current.png` | About twelve hexes across, today. |
| `wide-view-proposed.png` | The same view with this spec: blocks merged 3 by 3. |
| `whole-map-current.png` | The whole map, today. |
| `whole-map-proposed.png` | The whole map with this spec: blocks merged 4 by 4. |
| `reference/three-js-distance-study.js` | The mockup source, for the exact numbers it used. Not code to port. |

The interactive mockup is at https://claude.ai/artifact/LdGnoEoWT5CwjSfP9BUHpT. Scroll to zoom and use the "Cities" buttons to compare. The note at the bottom shows the street square size in pixels and the current merge step.

## Terms

| Term | Meaning |
| --- | --- |
| Street square | One square of a hex's street grid. A block or a heap stands in the middle of a square. |
| Block | The box drawn in a street square of a standing urban cell. |
| Heap | The rubble drawn in a street square of a lost urban cell. |
| Level | The low, medium, or high density of a block, as the build assigns it today. |
| Square size | The width of one street square on screen, in pixels, for a square near the middle of the view. |
| Merge step | How many street squares along each side are combined: 1 (not merged), 2, 3, or 4. |
| Group | A set of merge step by merge step neighbouring street squares that is drawn as one thing. |
| Merged block | The one larger block drawn for a group. |
| Merged heap | The one larger heap drawn for a group. |

## Why Cities Look Like Barnacles

There are too many blocks and each is too small on screen. A block a few pixels wide cannot read as a building, and hundreds of them read as a texture. Other strategy games avoid this by showing a city as a small number of buildings that are large enough to recognise at any distance. Merging does the same while staying true to which parts of the city stand and which are lost.

## Scope

1. This spec applies to the strategic map only.
2. Battle maps must not change. A battle is meant to look busier, and it already looks good.
3. It applies to both city blocks and rubble.

## The Distance Measure

1. Merging is driven by square size, the on-screen width of one street square in pixels. This is the same kind of measure the build already uses to fade street lines.
2. The merge step must follow this table.

| Square size | Merge step | A group is |
| --- | --- | --- |
| 15 px or more | 1 | One square. The city looks exactly as it does today. |
| 8 px up to 15 px | 2 | 2 by 2 squares |
| 5 px up to 8 px | 3 | 3 by 3 squares |
| Under 5 px | 4 | 4 by 4 squares |

3. With these steps a building stays between about 14 and 30 pixels wide on screen at every distance.
4. The merge step depends only on the camera. It does not depend on the city, the turn, or the player.
5. In the owner's two screenshots, the close view has squares of about 30 pixels and the far view about 10 pixels. So the first is untouched and the second is merged 2 by 2.
6. The step must not flicker when the camera rests near a boundary. Once a step changes, it should not change back until the square size has moved about 1 pixel past the boundary.

## Groups

1. Groups are cut from the hex's own street grid, counted from the middle of the strategic hex, so a group never crosses a hex border and is turned to the city turn.
2. The groups of a hex at a given merge step must always be the same. They must not depend on the camera position or on the order in which things load. Every player sees the same groups.
3. A group is drawn only if at least 35% of its squares hold a block or a heap. A nearly empty group shows nothing. This keeps a city's outline from growing as it merges.
4. Each drawn group is either a merged block or a merged heap. A group with no lost square is a block, and a group with no standing square is a heap.
5. Among the mixed groups of a hex, heaps must be chosen so that the share of merged heaps in the hex matches the share of lost blocks in the hex, to within one group. A group with a larger lost share must become a heap before a group with a smaller one, and ties are broken by a fixed hash of the group, never at random. A simple majority rule must not be used: the build mixes rubble and blocks finely, as `build-screenshot-mixed-rubble.png` shows, and a majority rule makes a half-destroyed city look nearly whole.
6. The choice must be stable. Losing one more block changes at most one group.
7. Squares that hold no block today, such as those on water, under the hex's piece, or on a cell with a city name, airport, or seaport, are never counted and never covered.

## Merged Blocks

### Footprint

1. A merged block is centred on the squares of its group that hold a block or a heap.
2. Its footprint should be 78% of the width and depth of the area those squares span, so a gap stays between neighbouring merged blocks.
3. It is turned to the city turn, as every block is.
4. It must stay inside its strategic hex, off water, and clear of the hex's piece. Because it lies inside squares that already pass those tests, this follows from rule 1.

### Height

1. A merged block takes the level of its highest member: high if any member is high, otherwise medium if any is medium, otherwise low.
2. Its height is the height of its tallest standing member, multiplied by a factor for its level: 0.7 for low, 1.0 for medium, 1.35 for high.
3. The factors stretch the skyline. Fringes get lower and cores get taller, so the shape of a city reads from far away.
4. A high merged block has the stepped top: the full footprint to 72% of its height and 62% of the footprint above.
5. The tallest merged block is about 1.3 units high. It must stay below a hovering piece on flat ground, as blocks do today.

### Look

1. A merged block is drawn exactly as the build draws a block today: the same roof and side colours in every palette, the same small variation, and the same edge lines with the same fade by on-screen size.
2. Its roof colour variation is taken from its tallest member, so it does not change as the camera moves.
3. It casts no shadow and takes no click, as today.

## Merged Rubble

1. A merged heap is one heap in the build's existing heap shapes, scaled up with the merge step. Like heaps today, it may be wider than a block and may spill past its squares.
2. It keeps the build's heap colours exactly: the brown tops, the gray sides, and the glowing orange cinder sides. Cinders pulse as they do today.
3. Smoke must continue. Each merged heap is a smoke source. The smoke shows and fades by the same distance rule as today, so a lost district still reads as burning from every distance at which smoke shows now.
4. A plume from a merged heap should be larger than a plume from a single heap, in proportion to the merge step, so the amount of smoke over a lost district looks about the same before and after a merge.
5. A district that is partly lost shows a mix of merged blocks and merged heaps, group by group. The player can still see roughly how much of a city is gone and where.

## Clearance Lights

1. Building lights must continue on merged blocks.
2. At a merge step above 1, a hex lights its tallest high merged blocks, at most six in the hex, as the build caps lights today. A hex with no high merged block has no lights.
3. A light sits on the middle of the merged block's top tier, in the controller's colour, with the same pulse and the same random timing.
4. The bead and halo should grow with the merge step so they keep their size relative to the building: 1.45 times at step 2, 1.9 times at step 3, and 2.35 times at step 4.
5. The distance at which lights show does not change. In practice lights will mostly be seen at steps 1 and 2.
6. When a merged block becomes a merged heap, its light goes, and the next tallest high merged block in the hex takes it.

## Street Lines And Tint

1. Street lines must be gone before blocks merge, because a merged block spans the lines between its squares. Lines must be full when a square is 19 pixels or wider and gone at 15 pixels, with a straight fade between. This replaces the December 30 rule of 6 and 3 pixels.
2. The rule that a visible line is never thinner than 1 pixel stays.
3. The paved tint stays as it is today at every distance.
4. Nothing else is added to the ground. There is no darker ground under cities.

## Changing Step

1. A change of merge step must not be a sudden swap. The outgoing blocks and heaps should sink into the ground while the incoming ones rise, over about a quarter of a second.
2. With "Reduce motion" on, the change should be a quick cross-fade instead.
3. Lights and smoke move with their blocks and heaps and must not flash during the change.

## What Stays The Same

1. The close view. With squares 19 pixels or wider, a city looks exactly as it does today. Between 19 and 15 pixels only the street lines differ, as they fade. Compare `close-view-current.png` with `close-view-proposed.png`.
2. Battles, in every respect.
3. Where single blocks stand, their footprints, colours, city turns, and levels at step 1.
4. No symbol replaces a city at any distance. Cities are buildings at every zoom.
5. Named-city disks, airport and seaport marks, names, roads, and railways.
6. Draw order. Merged blocks and heaps take the place of blocks and heaps in it.
7. The "Urban blocks and rubble" switch hides merged blocks and merged heaps. The smoke switch and "Reduce motion" act on merged smoke and lights as they act today.
8. Unexplored hexes show none of this. An explored hex out of sight dims merged blocks and heaps as it dims blocks and heaps today, and leaves lights and smoke undimmed as today.
9. The Night palette colours merged blocks as it colours blocks.

## Options Considered And Not Chosen

1. **Flattening distant cities into a pale built-up area.** Tried and rejected by the owner. Cities became pale blobs with nothing to look at.
2. **A darker ground under merged blocks.** Rejected by the owner.
3. **Replacing cities with symbols at wide views.** Rejected by the owner.
4. **Fewer buildings at every distance.** Not chosen. The close view is good and is kept.
5. **Looser packing.** Not chosen. It shows more grass between blocks and makes the speckle worse.

## Mockup Differences

- The mockup invents its own conurbation. Its cells, squares, and counts are not the game's.
- The mockup swaps steps instantly. The game must blend, by the rules under Changing Step.
- The mockup has no smoke, and its cinders do not pulse. The game keeps smoke and pulsing cinders.
- The mockup's colours are approximate. Its blocks are paler and its heaps browner than the build's. Use the build's colours.
- The mockup draws blocks unlit and with no edge lines.
- The mockup's heaps are three plain slabs, not the build's heap shapes, and its rule for choosing heaps is a simple approximation of rule 5 under Groups.
- The mockup shows lights at every merge step in `merge-steps.png`, because that image forces the steps at one close camera position. In the game, lights show only within their existing distance.
- The mockup's "current" look is an imitation of the build for comparison only.
- The mockup has no step hold near a boundary.

## Acceptance Checks

1. With squares 19 pixels or wider, a city on the strategic map looks exactly as it does in the build today.
2. At each merge step, every building on screen is between about 14 and 30 pixels wide.
3. At steps 2, 3, and 4, a large city shows a visible skyline: cores clearly taller than fringes.
4. A city's outline does not grow noticeably when it merges.
5. No merged block or heap crosses a hex border, lies on water, or sits under the hex's piece.
6. All merged blocks in a hex are parallel, at the hex's city turn.
7. In a hex where about half the blocks are lost, about half the merged groups are heaps, at every merge step. A hex with a single lost block shows at most one merged heap.
8. Merged heaps show cinders, and smoke rises from them at every distance where smoke shows today.
9. Lights show on the tallest high merged blocks within the existing light distance, in the controller's colour, pulsing out of step, and no hex shows more than six.
10. No street line is visible once blocks are merged.
11. Zooming slowly across a step boundary shows a short blend, not a single-frame swap, and resting near a boundary does not flicker.
12. Panning the camera at a fixed zoom changes no merged block or heap.
13. Two players in the same match see the same merged city at the same zoom.
14. With "Urban blocks and rubble" off there are no merged blocks or heaps. Unexplored hexes have none.
15. A battle map looks exactly as it does today at every zoom.
16. No city is replaced by a symbol at any zoom, and no extra ground colour appears under a city.
17. Every colour of a merged block, heap, cinder, plume, and light matches the colour the build uses for the unmerged one.

## Assumptions To Confirm

1. **The pixel boundaries.** 15, 8, and 5 pixels come from the owner's two screenshots and the mockup. Tune them by eye in the build, keeping buildings a readable size at every zoom.
2. **The height factors.** 0.7, 1.0, and 1.35 are the author's choice to stretch the skyline. If merged cores look too tall beside pieces, lower the high factor first.
3. **The 35% rule.** It keeps outlines tight. If small towns vanish at wide views, relax it so every city hex with at least one block shows at least one merged block or heap.
4. **Light and smoke growth.** The growth factors are the author's choice and were not mocked for smoke.
5. **The blend.** A quarter of a second and the sink-and-rise motion are the author's choice.

## Documents To Update

When this is built, update in the same change:

- `doc/ux/map-surface.md`: the blocks and rubble rows of the models table, the paragraphs on where a block stands, Streets (new fade distances), Cinders and smoke, Clearance lights, and a Known Deviations entry recording the owner's choice of January 1, 2027.
- The settings document, if it describes what the "Urban blocks and rubble" and smoke switches cover.

## Value Reference

| Item | Value |
| --- | --- |
| Step 1, not merged | Street square 15 px or wider |
| Step 2, 2 by 2 | 8 px up to 15 px |
| Step 3, 3 by 3 | 5 px up to 8 px |
| Step 4, 4 by 4 | Under 5 px |
| Step hold near a boundary | About 1 px |
| Group drawn when | At least 35% of its squares hold a block or heap |
| Heaps among groups | Share of heaps in a hex matches its share of lost blocks, most-lost groups first |
| Colours | The build's current colours, in every case |
| Merged footprint | 78% of the span of its filled squares |
| Height factor by level | Low 0.7, medium 1.0, high 1.35, times the tallest member |
| Stepped top | High merged blocks: 72% of height, 62% of footprint |
| Light growth | 1.45, 1.9, 2.35 times at steps 2, 3, 4 |
| Lights per hex | At most 6, tallest high merged blocks |
| Street lines | Full at 19 px squares, gone at 15 px |
| Step change | About 0.25 s sink and rise, cross-fade under Reduce motion |
| Scope | Strategic map only, blocks and rubble |
