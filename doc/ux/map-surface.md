# Map Surface

The 3D map that every mode draws on, and the camera over it.

## Purpose

Show the world or a region as raised terrain, with the territory, explored and unexplored hexes, units and marks that this seat's view holds, and let the player move the camera and pick a hex or a stack.

## Availability

Drawn from the moment the first view of a match arrives, until the match is left. The map proof of the earlier milestone draws the same terrain and stays available through its launch options. The new-game screen shows the preview of the chosen map behind its panel, as in the reference. The loading screen has no map behind it.

## Information Displayed

- **Terrain and relief.** Raised ground from the elevation packs, with the terrain colors, dark hex edges and trees of the map look in [../ux-specification.md](../ux-specification.md), Map Look. The Relief exaggeration setting applies at once. Tokens hover above the ground at every setting.
- **Territory.** Borders show who controls a hex, and the terrain keeps its own color: no hex is tinted. The borders lie on the raised ground. The rules are the reference's (`resolveOwnershipBorderStyle`, `drawOutlinedHomeRegionOwnershipBorders`):
  - Each hex that a seat controls, and whose controller this seat knows, has its whole outline drawn in the controller's map color from [../ui-style-guide.md](../ui-style-guide.md). The line is three times as wide as the normal hex edge, at least 2.7 px, and 75% opaque.
  - Each home hex always has a solid outline with a dashed line inside it. The outline shows the controller, and is gray (`#b0b0b0`) when nobody controls the hex or this seat does not know who does. The dashed line shows whose home it is, in that seat's map color, or `#222222` when two or more homes share the hex. It is half as wide, 1.5 line widths further in, with dashes of 2.6 and gaps of 1.8 times its own width, measured along the edge. The dashes are cut evenly around the outline, so a hex has a whole number of them, and they stay on the ground when the camera moves. The port's line is a little wider and its dashes longer (see Known Deviations).
  - A hex that Neutral holds has both lines too, in `#1F1F1F`. On a home hex the dashed line keeps the home's color.
  - Any other hex keeps the normal dark edge.
- **Explored and unexplored hexes.** As in the reference, only an explored hex has its terrain color. An unexplored hex (fog on, and this seat has never seen it) has a neutral pale land and a pale sea, with the relief on both, and nothing else that tells its terrain class: no trees, no urban, rubble, airport or seaport marks, no fortification ticks, and no terrain chip in the selection panel. The thin hex edge, the territory borders and home lines that this seat may know, and the selection outline still show. An explored hex keeps its full color whether or not this seat sees it now, so there is no gray fog. It shows no controller unless this seat knows it, or the hex is in a home region. With fog off, and observing every side, every hex is explored. The water's shape comes from the coastline data and not from the terrain classes, so it shows on an unexplored hex as a base map's does.
- **Units.** Each unit is a coin in its seat's map color with a raised white rim and its type's symbol on top, hovering above the ground with a shadow below. Neutral units are `#141414` with a `#D9D9D9` rim and symbol. A hex with two or more units shows two overlapping coins, the second 6 px right of and 3 px above the first, as the reference's two markers do, with the top unit's symbol on top (a pile of two or more unit types shows the reference's mixed symbol, at half size and never mirrored, and a pile of two or more owners has the gray fill) and a count badge: a bold 13 px black number with a white halo at the upper right of the pile. A pile with a hired unit also shows `¤` in the same way, low on the top coin. The symbols are the reference's `static/units/*.svg` and face a direction that depends only on whether the owner is a human or an AI seat (`SeatSummary.Kind` in the view). A human seat's symbols are not mirrored, the way the reference draws its one human. Every AI seat's symbols are mirrored, and so are Neutral's, as in the reference. It is the same for every client, while playing and while observing, and a match with only AI seats mirrors them all. The last-seen coins, the dice chips' tokens and the toasts' inline marks follow the same rule. The selection panel's symbol is never mirrored, as in the reference. The count is the number of units that this seat can see in the hex. A hex that holds more than one owner draws its pile in gray (`#b0b0b0`) with a `#222222` symbol. A unit aboard a carrier is listed in its hex but has no coin of its own.
- **Order of a pile.** Units are ordered by owner (this seat first, then the other seats in seat order, then Neutral), then by type (naval, air, armor, infantry, missile), then by name. The first unit is on top.
- **Last seen.** An enemy that this seat saw earlier and cannot see now is drawn as a see-through coin at its last known hex: at 50% for a hex last seen one turn ago, 30% at two turns, and not at all after that. A marker disappears when the hex is seen again.
- **Airport and seaport marks.** As in the reference, the normal view shows one airplane (fill `#E8EEF6`, outline `#1A1F28`) on each explored hex that has any airport, and one anchor (fill `#6EB6F0`, outline `#0D1F35`) on each that has any seaport. There are no counts and no city mark. The glyph is 22% of the hex's width, a lone glyph is 1.2 times larger in area, the anchor is 1.03 times the airplane's size, a pair sits a tenth of the width apart on the diagonal with the airplane to the upper left, and the center is 14% of the width above the hex's center. Glyphs face the camera and stand above the ground, so a hill never cuts them.
- **Close view.** When one hex fills 80% of the view, until it falls to 70%, the marks move to their own cells at 1.2 times the area: the airplane and anchor on their cells, a yellow disk (`#F5CC00`, translucent black rim) on each other city cell, and rubble on the cells that were lost. Where the camera cannot zoom in that far, the thresholds are 90% and 79% of the largest fill that it reaches: a regional map reaches about 43%. The view says how many cells were lost and not which, so rubble takes the first cells of its kind in cell order.
- **Fortification ticks.** Fortified hexes show inward ticks on every edge in the controller's map color, or gray when this seat does not know the controller: one tick at 1 to 25% of the intact city, two at 26 to 50%, three at 51 to 75% and four at 76 to 100%.
- **Selection.** A gold ring on the ground under every selected stack, and an outline in this seat's map color around the selected hex, at least 1.8 px wide.
- **Scale.** A scale in metric and imperial units sits at the middle of the map's bottom edge, 12 px in. It measures the ground at the middle of the view, because the camera is tilted.
- **Names and lines.** Place and city names, the coastline, national and state borders, roads and railways, as in the reference's `map-surface.md`.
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

Territory borders and the "You" marking use this seat. Another seat's selection and orders are never drawn. A seat sees another seat's unit only where its own view sees it.

## Related Documents

- [../ux-specification.md](../ux-specification.md)
- [../architecture-v1.md](../architecture-v1.md), Map Rendering
- [../ui-style-guide.md](../ui-style-guide.md)
- [selection-model.md](selection-model.md)
- [input-map.md](input-map.md)

## Known Deviations

- **Darker water.** The reference's unexplored sea is about #A3C8E0 and its land about #F3F1EC. On the lit 3D map those two are hard to tell apart, so the user asked for darker water. Unexplored sea, inland water on unexplored hexes, the ground outside the hexes and the far edge are a mid blue (#4478AA, about #477EB8 on screen) and explored sea is a deeper blue (#24528A). Lit pale land against unexplored sea measures 3.2 to 3.7 to 1 in relative luminance, and unexplored against explored sea about 1.7 to 1. Land in shadow on a slope has about 2.4 to 1. `TerrainPaletteTests` keeps the first two.
- **Neutral ground edges and home dashes.** The thin hex edge on unexplored ground is a light gray, because the dark edge vanished on pale land under the lighting. Dark edges on explored terrain stay. The home dashes were first lightened toward white for the same reason, and then lost their seat color: all six seats looked white. They now keep the seat's own map color, 0.66 of the border's width instead of half of it, with dashes of 3.8 and gaps of 1.7 times the line's width and a faint white casing (0.4 px each side, 25% opaque). The first casing was 85% opaque and outweighed the color, so that the line looked like stitched lace at the middle zoom. The casing is only enough to keep a dark seat color readable beside the seat's own border on dark sea. The reference draws a plain colored line on a flat pale map and needs no casing.
- **Marks that carry a seat's color are not lit.** Territory borders, home dashes, the selection ring and the unit coins are drawn without the sun and sky, so their color on the screen is the seat's map color from [../ui-style-guide.md](../ui-style-guide.md). Lit, the teal `#115E59` showed as about `#3F8580`. A coin has no shading, as the reference's flat marker has none, and its shadow on the ground still shows. Territory borders are 85% opaque, not 75%, so that the seat color survives on bright ground.
- **Land inside a water hex.** The terrain data gives some hexes the Water class where the elevation data has land: the coast and ice of Antarctica, and small islands. The sea is drawn from the elevation data, so that land showed in the blue of the Water class, and Antarctica looked like sea. Land in a Water hex now takes the Coastal class's color (`#A3BB86`) equatorward of 58 degrees of latitude, so the coasts of Namibia, Madagascar, Java and India are not icy. Poleward of that it keeps a pale gray-blue (`#A9BCCD`, the reference's pale land under its 28% blue wash, a little darker so that the relief shows), which keeps Antarctica from looking like sea. The sea is drawn only where the elevation data says water. The Arctic color, a bright ice white, is unchanged, because it reads as land beside the sea.
- **Coins are 0.6 of a hex wide.** The reference draws a 36 px marker on a hex about 60 px wide. The start view is framed so that a hex is about 60 px wide, with the opening units centered and the camera tilted.
- **Scale bar.** The map scale sits at the bottom center of the map area, 12 px up, metric over imperial, as in the reference. Its length follows the ground distance at the middle of the picture, which is an approximation on the tilted map.
- **Later milestones.** Place names, coastlines, borders, roads and railways (G7.4), the legend, production labels, weather and tech icons, hex tooltips, the other console tabs, the chat panel, the game menu, Load game, the Forces section, Select Model, Game Options and the map preview (G4.2 and later) are not built.
- Coins are tipped toward the camera so that they read as round disks, as the reference's markers do, and are drawn 1.3 times larger than their placement radius, and are drawn without shading, so that type and side read at the middle zoom, which the reference's flat 18 px markers do not need.
- The direction of a unit symbol depends on whether its seat is human or AI, and not on the seat that plays or is viewed as. With one human this is what the reference does. With several humans, all of them face the human way, and a match with only AI seats mirrors side 1 too. The reference has one human and mirrors every other owner. The user chose this on December 13, 2026.
- The map preview behind the new-game panel comes with the console and panels work (G4.2).
- Place and city names, the coastline, national and state borders, roads and railways come with the short visual pass (G7.4). The preview requires them, and they can't be dropped.
- The coins have no visible, shaded edge and no stem down to their hex yet. Both come with the short visual pass (G7.4), as [../ux-specification.md](../ux-specification.md), Map Look, describes.
- The tilted 3D relief, the terrain colors and dark edges, the terrain hints, the coins and the camera differ from the reference's flat map by the user's decision. The gold ring lies on the ground, because a coin hovers above it and has a rim of its own.
- Every seat knows the current controller of each hex that it has explored, so borders also show out of sight. The reference shows its human only hexes in sight and homes ([../multiplayer-v1.md](../multiplayer-v1.md), Fog of War and Views).
- The close view's yellow disks mark every city cell of the map data, because the client does not load city names, which the reference needs to draw a disk.
- Production labels, weather and tech icons, the T inspection key, the legend and the tooltips come with the console and panels work.
- The reference's Shift-drag zoom box is not built.
- Tactical entry markers and build markers come with the battle and console milestones.

## Open Questions

None.

## Code Entry Points

`MatchMap`, `UnitLayer`, `MarkLayer`, `InfraLayer` and `CameraRig` in `AgentWars.Godot`, `InfraMarks`, `InfraGlyphs` and `CloseViewGate` in `AgentWars.Presentation`, `MapBoard` and `MapFraming` in `AgentWars.Presentation/Board`.
