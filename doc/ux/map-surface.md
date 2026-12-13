# Map Surface

The 3D map that every mode draws on, and the camera over it.

## Purpose

Show the world or a region as raised terrain, with the territory, fog, units and marks that this seat's view holds, and let the player move the camera and pick a hex or a stack.

## Availability

Drawn from the moment the first view of a match arrives, until the match is left. The map proof of the earlier milestone draws the same terrain and stays available through its launch options. The new-game screen and the loading screen have no map behind them.

## Information Displayed

- **Terrain and relief.** Raised ground from the elevation packs, with the terrain colors, dark hex edges and trees of the map look in [../ux-specification.md](../ux-specification.md), Map Look. The Relief exaggeration setting applies at once. Tokens hover above the ground at every setting.
- **Territory.** A hex takes its controller's map color from [../ui-style-guide.md](../ui-style-guide.md), at the tint strengths of the map proof. Neutral and uncontrolled ground keep the terrain color.
- **Fog.** When fog is on, a hex that this seat does not see now is grayed and darkened, and its terrain stays readable. A hex that this seat has not explored shows no controller. Observing every side draws no fog.
- **Units.** Each unit is a coin in its seat's color with a raised rim and its type's symbol on top, hovering above the ground with a shadow below. A hex with several units shows one pile. The pile shows the top unit's symbol and a count badge. The count is the number of units that this seat can see in the hex. A hex that holds more than one owner draws its pile in gray with a dark symbol. A unit aboard a carrier is listed in its hex but has no coin of its own.
- **Order of a pile.** Units are ordered by owner (this seat first, then the other seats in seat order, then Neutral), then by type (naval, air, armor, infantry, missile), then by name. The first unit is on top.
- **Last seen.** An enemy that this seat saw earlier and cannot see now is drawn as a muted marker at its last known hex. A marker disappears when the hex is seen again.
- **Airport and seaport marks.** As in the reference, the normal view shows one airplane (fill `#E8EEF6`, outline `#1A1F28`) on each explored hex that has any airport, and one anchor (fill `#6EB6F0`, outline `#0D1F35`) on each that has any seaport. There are no counts and no city mark. The glyph is 22% of the hex's width, a lone glyph is 1.2 times larger in area, a pair sits a tenth of the width apart on the diagonal with the airplane to the upper left, and the center is 14% of the width above the hex's center. Glyphs face the camera and stand above the ground, so a hill never cuts them.
- **Close view.** When one hex fills 80% of the view, until it falls to 70%, the marks move to their own cells at 1.2 times the area: the airplane and anchor on their cells, a yellow disk (`#F5CC00`, translucent black rim) on each other city cell, and rubble on the cells that were lost. Where the camera cannot zoom in that far, the thresholds are 90% and 79% of the largest fill that it reaches: a regional map reaches about 43%. The view says how many cells were lost and not which, so rubble takes the first cells of its kind in cell order.
- **Fortification ticks.** Fortified hexes show inward ticks on every edge in the controller's color: one tick at 1 to 25% of the intact city, two at 26 to 50%, three at 51 to 75% and four at 76 to 100%.
- **Selection.** A gold ring on the ground under every selected stack, and a ring for the selected hex.
- **Orders and playback.** Lines, reach outlines, flights, shots, marks and dice chips are described in [map-overlays.md](map-overlays.md) and [resolution-playback.md](resolution-playback.md).

### Opening Camera

A match opens with the camera framing the match's bounds (the whole map for a regional map, the world for the global map), then one zoom level closer toward this seat's infantry and armor, or any unit, or no closer when the seat has none. Home returns to the view that fits the map in the window, and that view follows the window's shape. Observing with the next-turn checkbox ticked frames the visible units once per turn, with three hexes of padding on one axis, inside the same limits.

### Camera

The camera is tilted 55 degrees and fixed at that angle. Drag pans, the wheel zooms toward the pointer, and Q and E turn the camera without changing the zoom. The zoom limits follow the window's shape. The global map scrolls east and west without end, and its zoom stops before the ends of the world come into view. It ends visibly at the north and south. Everything on the ground belongs to its terrain column, so it scrolls across 180 degrees with the ground.

## Inputs and Responses

- A press is tested against the coins first, then the ground, because coins hover. A press on a coin counts as a press on the coin's hex.
- The press goes to the selection rules in [selection-model.md](selection-model.md) and the order rules in [order-lifecycle.md](order-lifecycle.md). Camera keys and wheel are in [input-map.md](input-map.md).
- Panels take their own clicks. A click on a panel never picks a hex.

## States

| State | Map |
|---|---|
| Planning | Board of the current view, drafts and standing orders drawn |
| Playback | Board of the turn before, animated by the playback, then the board of the new view |
| Observe | Every side, or one seat's fog |
| Knocked out, Match over | The last board, under the dialog |

## Invariants

- The map draws only the view that the host sent for this seat. Fog is enforced by the host, so the client has nothing hidden to draw.
- Nothing stands where a coin could be: trees leave the middle of a forest hex free.
- A mesh whose shader moves it, and every multi-mesh, has its own bounding box, so nothing is culled while it is on screen.
- No mesh, material or node is created per frame. They are built when a view arrives and only moved or recolored while it plays.
- Turning the camera never changes the zoom.

## Strategic and Tactical Differences

Only the strategic map is built. The battle map uses the same camera at a closer range, with the battle milestone.

## Several Humans

Territory colors and the "You" marking use this seat. Another seat's selection and orders are never drawn. A seat sees another seat's unit only where its own view sees it.

## Related Documents

- [../ux-specification.md](../ux-specification.md)
- [../architecture-v1.md](../architecture-v1.md), Map Rendering
- [../ui-style-guide.md](../ui-style-guide.md)
- [selection-model.md](selection-model.md)
- [input-map.md](input-map.md)

## Known Deviations

- Place names, borders, roads and rails come with the visual pass before the preview. The close view's yellow disks mark every city cell of the map data, because the client does not load city names, which the reference needs to draw a disk.
- Production labels, weather and tech icons, the T inspection key, the legend and the tooltips come with the console and panels work.
- The reference's Shift-drag zoom box is not built.
- Tactical entry markers and build markers come with the battle and console milestones.

## Open Questions

None.

## Code Entry Points

`MatchMap`, `UnitLayer`, `MarkLayer`, `InfraLayer` and `CameraRig` in `AgentWars.Godot`, `InfraMarks`, `InfraGlyphs` and `CloseViewGate` in `AgentWars.Presentation`, `MapBoard` and `MapFraming` in `AgentWars.Presentation/Board`.
