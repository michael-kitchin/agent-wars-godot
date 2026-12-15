# Map Surface

The 3D map that every mode draws on, and the camera over it.

## Purpose

Show the world or a region as raised terrain, with the territory, explored and unexplored hexes, units and marks that this seat's view holds, and let the player move the camera and pick a hex or a stack.

## Availability

The map shows from the moment the first view of a match arrives until the match is left. The new-game screen shows a preview of the chosen map behind its panel, as in the reference. The loading screen has no map behind it. The map proof draws the same terrain and opens only through its launch options.

## Information Displayed

### Terrain and Exploration

The ground is raised from the elevation packs, with the terrain colors, dark hex edges and trees that [../ux-specification.md](../ux-specification.md) describes under Map Look.

As in the reference, only an explored hex has its terrain color. A hex is unexplored when fog is on and this seat has never seen it.

| Hex | What shows |
|---|---|
| Explored | Its full terrain color, whether or not this seat sees it now. There is no gray fog |
| Unexplored | A neutral pale land and a dark blue sea, lighter than the explored one, with the relief on both, and nothing else that tells its terrain: no trees, no airport, seaport, city or rubble marks, no fortification ticks, and no terrain chip in the selection panel |
| Both | Light from a low, warm sun, with the palette's colors unchanged on flat ground. The thin hex edge, the territory borders and home lines that this seat may know, and the selection outline |

With fog off, and while observing every side, every hex is explored. The shape of the water comes from the elevation data's water mask and not from the terrain classes, so it shows on unexplored hexes as a base map's does.

Faint ripples move over the sea at the nearer views (`SeaRipples`): the shader reads one gray noise texture twice, at two scales that drift in opposite directions, and varies the sea's brightness by up to 14% with it. They run at full strength up to 60% of the map's largest camera distance and fade to nothing at 75%, so the global map's wide view has none, because it has no drawing time to spare, and every region opens with them. The minimap has none. The reference has no ripples. They are a decision of the visual pass.

### Territory

Borders show who controls a hex. The hex itself is never tinted. The rules are the reference's (`resolveOwnershipBorderStyle`, `drawOutlinedHomeRegionOwnershipBorders`):

- **Controlled hex.** A hex whose controller this seat knows has its whole outline in the controller's map color. The line is three times as wide as the normal hex edge and at least 2.7 px.
- **Home hex.** It always has a solid outline with a dashed line inside it. The outline shows the controller, and is gray (`#b0b0b0`) when nobody controls the hex or this seat does not know who does. The dashed line shows whose home it is, in that seat's map color, or `#222222` when two or more homes share the hex.
- **Neutral hex.** A hex that Neutral holds has its outline in `#1F1F1F`. On a home hex the dashed line keeps the home's color.
- **Any other hex** keeps the normal thin edge.

The middle of the dashed line lies 1.5 border widths inside the edge of the hex. Its dashes are cut evenly around the hex, so a hex has a whole number of them and they stay on the ground when the camera moves.

### Units

Each unit is a coin in its seat's map color, with a white rim and a white type symbol. Neutral's coins are `#141414` with a `#D9D9D9` rim and symbol. Coins face the camera, hover above the ground and cast a shadow on it. Each coin has a shaded edge that shows as a crescent below it, and a pile has one stem from the coin's lower rim down to the ground at that point, with a small disk at its foot, so that a hovering coin is not taken for one on the hex behind it. The stem is the coin's color darkened by 45%, and it fades with the coin and with a last-seen marker.

- **A pile.** A hex with two or more units shows two overlapping coins, however many units there are. The second coin is a third of a coin's radius to the right of the first and a sixth above it, the reference's 6 and 3 px on the screen, and the second coin and the count keep those places when the camera turns. A bold black number with a white halo at the upper right counts the units that this seat can see in the hex.
- **The symbol.** A pile shows the symbol of its top unit. A pile of two or more unit types shows the reference's mixed symbol at half size. A pile of two or more owners is gray (`#b0b0b0`) with a `#222222` symbol.
- **The order of a pile.** Units are ordered by owner (this seat, then the other seats in seat order, then Neutral), then by type (naval, air, armor, infantry, missile), then by name. The first unit is on top.
- **Hired units.** A pile that holds a hired unit also shows `¤`. A view tells a seat only about its own hired units. A replay of an Electron recording marks those of every side, as the reference does for an observer.
- **Units aboard.** A unit aboard a carrier counts in its hex but has no coin of its own.
- **Last seen.** An enemy that this seat saw earlier and cannot see now is a see-through coin at its last known hex: 50% opaque one turn after it was seen, 30% after two turns, and gone after that. It also goes when the hex is seen again.

The symbols are the reference's `static/units/*.svg`. A human seat's symbols are not mirrored, the way the reference draws its one human. Every AI seat's symbols are mirrored, and so are Neutral's. The direction comes from `SeatSummary.Kind`, so it is the same for every client, while playing and while observing. Last-seen coins and the tokens on dice chips follow the same rule. The selection panel's symbol and the mixed symbol are never mirrored.

### Airports, Seaports and Cities

**Normal view.** Each explored hex that has any airport shows one airplane (`#E8EEF6`, outline `#1A1F28`), and each that has any seaport shows one anchor (`#6EB6F0`, with a pale outline `#E3EEFA` and a thin dark rim `#0D1F35`). There are no counts and no city mark. The airplane is 22% of the hex's width, and the anchor 1.03 times that. A lone glyph has 1.2 times the area. A pair is shifted a tenth of the width along the diagonal, the airplane to the upper left. The glyphs face the camera, with their center 14% of the width above the hex's center.

**Close view.** When the hex in the middle of the view fills 80% of the view, until it falls to 70%, the marks move to their own cells at 1.2 times the area. An airplane or anchor stands on its cell, a yellow disk (`#F5CC00`, translucent black rim) on each other cell that has a city name, urban or not, and rubble on the cells that were lost. Where the camera cannot zoom in that far, the limits are 90% and 79% of the largest fill that it reaches (`CloseViewGate`). On a regional map a hex fills at most about 43%. The gate measures the hex in the middle of the view, as the reference does, and uses a span of at most 26.5 units for it, because the map stretches hexes near the poles up to 30 times. For an ordinary hex this means on at camera distance 22.2 or nearer and off at 25.3 or farther, so the wheel always ends in the close view. `view=closest` opens the camera at its nearest distance. The same switch shows state borders, roads, railways and city names.

### Fortification Ticks

A fortified hex shows inward ticks on every edge, in the controller's map color, `#1F1F1F` for Neutral, or gray (`#b0b0b0`) when this seat does not know the controller. There is one tick at 1 to 25% of the intact city, two at 26 to 50%, three at 51 to 75% and four at 76 to 100%.

### Selection, Scale, Names and Lines

- **Hex edges.** A thin line of about 1.6 px, equally wide everywhere on the screen and at every zoom but the closest, where it grows with the hexes.
- **Selection.** A gold ring lies on the ground under every selected stack. The selected hex has an outline in this seat's map color, 2 px wide on each side of the border, and wider close to the ground.
- **Scale.** A scale in metric and imperial units sits at the middle of the map's bottom edge, 12 px in.
- **Names and lines.** Place names, city names, the coastline, national and state borders, roads and railways, as in the reference's `map-surface.md`. The coastline is built: a pale blue core of 1.5 px over a dark blue outline of 3.4 px, drawn by the terrain shader where land meets sea at every zoom, under every hex mark. National borders are built too: a dark plum core of 2.2 px over a cream outline of 4.8 px, drawn as a ribbon of constant width on the ground, solid for a border and dashed for a disputed one, under every hex mark. They show from zoom 4 (distance 141 and nearer on the global map, always on a region) and in the detail view. State borders (a 1.1 px plum core over a 2.6 px cream outline, dashed 4 and 3), roads (a cream core of 2 px over a brown outline of 3.6 px) and railways (white dashes of 5 and 6 over a black line of 3 px) show only in the detail view, over the last two wheel steps. Their tiles are made on a worker when the camera is within distance 36, nearest first, at most 60 are kept, and the map waits in its loading state while a tile that the view shows is missing. From the bottom the lines lie in the order of the coastline, state borders, disputed state borders, national borders, disputed national borders, roads and railways, all under the hex marks. A battle's map has no coastline and no borders.
- **Names.** Continents, countries, states, oceans and seas are written as the reference writes them, from the name pack (`basemap/vectors/map_labels.json.zip`) with its zoom table, styles, 150-name limit, placement, nudging and water settling ported. In the detail view the names of the cities of explored hexes join them, 14 to 23 px by the hex's width. Each name is a billboarded label of fixed screen size on the ground, in Noto Sans (the reference's font), drawn at twice its size with a halo of the same width, so it stays sharp. They are placed on a worker, at most once in six frames while the camera moves, and keep their anchor from update to update so that they do not jump. A name that would touch a city name or a hex's own label moves or is dropped. Contrast of ink over ground is checked in the tests, and was measured on the screen at 6.2 to 7.1 for the dark names on land.
- **Orders and playback.** Lines, reach outlines, flights, shots, marks and dice chips are described in [map-overlays.md](map-overlays.md) and [resolution-playback.md](resolution-playback.md).

### Camera

The camera is tilted 55 degrees and fixed at that angle. Drag pans, the wheel zooms toward the pointer, Shift-drag zooms to a box, and Q and E turn the camera without changing the zoom. The global map scrolls east and west without end, and its zoom stops before the ends of the world come into view. It ends visibly at the north and south. A regional map can be seen whole. The zoom limits follow the window's shape.

**Opening view.** A match opens centered on this seat's infantry and armor, or on any of its units when it has neither, as the reference does: the whole map is fitted into the window and the view then zooms in one level. The fit ignores the tilt, with a fifth more room, so that a hex is about 60 px wide on a window of 1,280 by 720, and it stays inside the zoom limits, so the global map opens at its widest zoom. A match that observes every side opens on the middle of the map at the same distance. When an observer's next turn starts by itself, the camera fits the box around the visible units, padded by three hexes, within the same limits. `view=`, `look=` and `turn=` change this ([launch options](../../AGENTS.md#running-the-map)).

**Home** returns to the opening view.

**While the next turn starts by itself.** Once each turn, the camera moves to the middle of the visible units and keeps the player's zoom.

**The console.** When it opens or folds, the middle of the view moves to the middle of the map area that is left, at the same zoom.

## Inputs and Responses

- A press is tested against the coins first, then the ground, because coins hover. A press on a coin counts as a press on the coin's hex. Last-seen coins are not picked.
- The press goes to the selection rules in [selection-model.md](selection-model.md) and the order rules in [order-lifecycle.md](order-lifecycle.md). The keys and the wheel are in [input-map.md](input-map.md).
- Panels take their own clicks. A click on a panel never picks a hex.

## States

| State | Map |
|---|---|
| Planning | Board of the current view, drafts and standing orders drawn |
| Playback | Board of the turn before, animated by the playback, then the board of the new view |
| Observe | Every side, or what one seat knows |
| Knocked out | Every side, under the dialog. While another human still plays, this seat's last board |
| Match over | The last board, under the dialog |

## Invariants

- The map draws only the view that the host sent for this seat. Fog is enforced by the host, so the client has nothing hidden to draw. Until the first view arrives, every hex is drawn as unexplored.
- Nothing stands where a coin could be: trees leave the middle of a forest hex free.
- A mesh whose shader moves it, and every multi-mesh, has its own bounding box, so nothing is culled while it is on screen.
- No mesh, material or node is created per frame. They are built when a view arrives or when a line first shows, and then only moved, recolored or hidden.
- Turning the camera never changes the zoom.

## Strategic and Tactical Differences

Only the strategic map is built. The battle map uses the same camera at a closer range, with the battle milestone (G5).

## Several Humans

Territory borders and the "You" marking use this seat. Another seat's selection and orders are never drawn. A seat sees another seat's unit only where its own view sees it.

## Related Documents

- [../ux-specification.md](../ux-specification.md)
- [../architecture-v1.md](../architecture-v1.md), Map Rendering
- [../ui-style-guide.md](../ui-style-guide.md)
- [selection-model.md](selection-model.md)
- [input-map.md](input-map.md)

## Known Deviations

### The User's Decisions

- **The 3D map itself.** The tilted relief, the terrain colors and dark edges, the terrain hints, the coins and the camera replace the reference's flat map, its paler fills and its flat markers.
- **Camera keys.** Q, E and Home are new. The zoom keys zoom on the middle of the view, and the wheel toward the pointer.
- **Darker water.** The reference's unexplored sea (`#A3C8E0`) is hard to tell from its land (`#F3F1EC`) on the lit map. Here unexplored sea, the ground outside the hexes and the minimap's sea are `#234870`, explored sea is `#15335A`, and unexplored land is `#E8E4D8`. On the screen, lit pale land against unexplored sea measures about 7.6 to 1. The explored sea is dark enough that the darkest seat colors show on it. `TerrainPaletteTests` checks the contrast of the colors.
- **The direction of symbols.** With several humans, all of them face the human way, and a match with only AI seats mirrors side 1 too. The reference has one human and mirrors every other owner.
- **Known controllers.** Every seat knows the current controller of each hex that it has explored, so borders also show out of sight. The reference shows its human only the hexes in sight and the homes ([../multiplayer-v1.md](../multiplayer-v1.md), Fog of War and Views).

### Readability on the Tilted, Lit Map

- **Colors that tell a seat are not lit.** Borders, home dashes, the selection outline, the selection ring and the coins are drawn without the sun and sky. Lit, the teal `#115E59` showed as about `#3F8580`.
- **Borders are 85% opaque,** where the reference has 75%, so the seat's color holds on bright ground.
- **Home dashes are wider.** They are 0.6 of the border's width with dashes of 3.8 and gaps of 1.7 times their own width, where the reference has 0.5, 2.6 and 1.8. They have no casing, as in the reference: a white one broke up into specks on the sea.
- **Anchors have a pale outline inside a thin dark rim.** The reference's dark outline alone vanished on the dark sea.
- **Unexplored hexes have a light gray edge.** A dark edge vanished on pale land under the lighting.
- **Land inside a hex of the Water class** has its own color. The sea is drawn from the elevation data, which has land in some of those hexes, and the Water class's blue made Antarctica look like sea. Equatorward of 58 degrees that land takes the Coastal color (`#A3BB86`), and poleward of it a pale gray-blue (`#A9BCCD`).
- **Coins are solid and have a stem.** The reference's marker is a flat circle. Here the coin has a shaded edge and a stem to the ground, because a coin that hovers over a tilted map would otherwise look like it stands on the hex behind it. This is a decision of the visual pass.
- **Coins face the camera.** They are tipped by the camera's tilt, so they read as round disks. A coin is 0.6 of a hex wide and grows with the zoom, with its rim, count and `¤`, where the reference's marker is 36 px at every zoom.
- **The coastline has its own colors and a dark outline.** The reference draws `6D8EA6` at 1.5 px, which has a contrast of 1.17 with the sea and the pale land here. The line follows the sea as the map draws it, so it can't disagree with it, where the reference draws its own coast data. Its colors and widths are tested to read on all eleven ground colors (`GroundLineStylesTests`).
- **National borders have their own colors and are wider.** The reference draws `4E6273` at 80% and 1.25 px, which has a contrast of 1.37 with the land here. The border is a dark plum core over a cream outline, so that it reads on every ground, and a ribbon on the relief keeps its width at any slope (`GroundLineStyles`). The global map uses the coarse border level and a region the fine one, as the reference's zoom bands do.
- **State borders, roads and railways have their own colors.** The reference draws roads as white on black at 75% and railways as black on white, which pass for the grid and the territory borders on this map. Each kind has a light and a dark part and a width of its own, and every two kinds differ in color, dash or width (`GroundLineStylesTests`).
- **The gold ring lies on the ground,** because a coin hovers above it and has a rim of its own.
- **The selected hex's outline** follows the border on both sides of it and is wider than the reference's.
- **The scale** measures the ground at the middle of the view, because the map is tilted.
- **Names are labels of the engine, not canvas text.** Each name is a billboarded label of fixed screen size with the engine's outline as its halo, drawn at twice its size for sharpness, so its edges differ slightly from the browser's text. The font, sizes, spacing, colors, zoom table and placement are the reference's.
- **Names are placed off the main thread and appear a few frames late.** A name shows when the worker is done, at most once in six frames while the camera moves. The global map's closest view has a slow spot at the first appearance of the city names (see Measured Frame Times in the architecture document).
- **Names do not yet keep clear of the hex labels and the inspection labels.** The placement takes a list of boxes to avoid, and nothing sets one yet.

### What the Data Does Not Hold

- A view says how many cells of a hex were lost and not which, so rubble takes the first cells of its kind in cell order.
- A live view does not say which units of another side are hired, so an observer of a live match sees no `¤` on them. The reference shows it for every side, and so does a replay.

### Not Built Yet

- With the console and panels work (G4.2): the map preview behind the new-game panel, production labels, weather and tech icons, the T inspection key, the legend, the build markers and the hex tooltips.
- With the battle milestone (G5): tactical entry markers and the battle map of a match.
- The terrain hints other than trees.

## Open Questions

None.

## Code Entry Points

- `AgentWars.Godot/Play`: `MatchMap` and `MapInput`.
- `AgentWars.Godot/Terrain`: `CameraRig`, `TerrainView` with `terrain.gdshader` (which draws the coastline) and the shared `hex_marks.gdshaderinc`, `CellLookLayer`, `UnitLayer`, `CoinStack`, `MarkLayer` and `InfraLayer`.
- `AgentWars.Presentation`: `MapBoard`, `MapFraming`, `InfraMarks` and `InfraGlyphs` in `Board`, `TerrainPalette` in `Map`, `DetailView`, `CloseViewGate` and `CameraPose` in `Surface`, and `MapZoom`, `MapDetailLevel` and `MapDrawOrder` in `Map`.
