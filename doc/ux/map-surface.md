# Map Surface

The 3D map that every mode draws on, and the camera over it.

## Purpose

Show the world or a region as raised terrain, with the territory, explored and unexplored hexes, units and marks that this seat's view holds, and let the player move the camera and pick a hex or a stack.

## Availability

The map shows from the moment the first view of a match arrives until the match is left. The new-game screen shows a preview of the chosen map behind its panel, as in the reference. The loading screen has no map behind it. The map proof draws the same terrain and opens only through its launch options.

## Information Displayed

### Terrain and Exploration

The ground is raised from the elevation packs, with the terrain colors, dark hex edges and terrain hints that [../ux-specification.md](../ux-specification.md) describes under Map Look.

| Terrain | Hint | In a hex, low, medium, high | Shows up to camera distance |
|---|---|---|---|
| Forest | Trees, 0.45 to 0.65 units high: conical evergreens (a short trunk and two stacked cones) outside the tropics, deciduous trees (a round low-poly crown on a short, darker trunk) between them | 28, 40, 52 | Every distance |
| Desert | Dunes: a low ridge 1.4 to 1.8 units long, all of a hex facing one wind direction within 15 degrees | 4, 6, 8 | Every distance |
| Desert | Rocks: a squashed, uneven double pyramid 0.2 to 0.3 units across | 4, 5, 6 | 140 |
| Plains | Grass tufts: three thin, leaning blades 0.15 to 0.2 units high | 21, 30, 39 | 90 |
| Arctic | Ice floes: a flat six-sided slab 0.5 to 0.9 units across | 7, 10, 13 | Every distance |
| Wetlands | Reeds: five thin blades 0.25 to 0.35 units high | 17, 24, 31 | 90 |
| Urban cells of a match | Blocks: a plain box in a warm concrete (`#CFC8BA`, a darker slate on Night), its long side 0.24, 0.28 or 0.34 units by its level, narrower where cells are close, its short side 0.6 to 1.0 of that, and 0.20 to 1.20 units high by its level's band, on each standing urban cell of an explored hex | At most 24 | Every distance |
| Lost urban cells of a match | Rubble: a heap of tilted, broken slabs in one of four shapes (a rounded pile, a leaning slab, a long spill or two clusters), as wide as its block or squashed to 0.85 of it along either axis, its height times 0.8 to 1.1, all by the cell's hash, 0.075 to 0.15 units high times its level's step, in a brown (`#907466`) that no palette changes | At most 24 | Every distance |
| Coastal, Mountain, land in a Water hex | None | 0 | |

**Never on water.** No part of a model stands where the map draws water, such as a lake inside a land hex, on the world map or in a battle. A model whose footprint would touch water is left out, and so is each block or heap of a battle city's cluster that would. The footprint is the model's middle and eight points of its outline, turned and sized as it is drawn, and one texel of margin (`HintPlacement.IsDry`, `HintFootprint`). A texel is water from half water share up, except for a block or a heap of rubble, which take a stricter quarter share, because the terrain blends water into coast texels below half. A tactical cell whose terrain is Water counts as water, so it holds no block and no heap.

No city rubble disk is drawn on a cell whose center is water or whose terrain is Water, on the world map and in a battle, with the Urban blocks and rubble effect on or off, and a lost airport or seaport keeps its mark (`InfraMarks.IsWet`). A rubble disk lies on the ground (`InfraMarks.RubbleDiskHeight`), because a tilted camera saw a floating one over the sea behind its coast cell.

**Which tree.** A forest between the Tropic of Cancer and the Tropic of Capricorn (23.44° north and south) draws deciduous trees, and a forest outside them draws conical evergreens (`ForestTrees`). Each forest cell's center latitude decides, and a strategic hex with any forest tactical cell between the tropics draws all of its trees deciduous, so a hex that straddles a tropic is deciduous throughout. A forest hex with no forest tactical cell goes by its own center. A battle asks the same of the hex that each of its cells belongs to, so a place keeps its trees on both maps. Only the model differs: the levels, counts, places, sizes and colors are the same, and the Terrain hints switch hides both kinds.

**Levels.** Every kind stands in three levels, so that the middle of a large forest, desert or city stands taller and denser than most of its edge (`HintLevels`). Every cell of a kind starts low. A cell with at least four neighbors of its kind, at any level, is medium, and a medium cell with at least four medium neighbors is high. A neighbor off the map counts as another kind. So lone cells, lines and a region's corners stay low, the straight sides of a region are mostly medium, and its inside is high.

Four is the lowest number that gives high hexes in the forests and deserts of the world maps while most of a region's rim stays below high: about a quarter of the rim hexes of Western Europe and a tenth of the global map's are high, against nearly all inner hexes. The world map counts strategic hexes of one terrain, a battle counts tactical cells of one terrain, and a block counts every urban tactical cell of the map, across the strategic hexes. All of them are counted from the whole map once, when it loads, so a level never changes during a match, not when fog lifts and not when a city cell is lost.

- A low, medium and high model is 0.8, 1.25 and 1.7 times the height given above, except for blocks and rubble.
- A block is one for each cell, so it widens instead, 0.85, 1.0 and 1.2 times, and its height is spread by the cell's hash over a band of its level (`UrbanHeights`), so every high block stands above every medium one and every medium block above every low one. The bands are shares of the map's top height: low 1/6 to 0.283, medium 1/3 to 0.583 and high 2/3 to 1. The world map's top is 1.20 units, which gives 0.20 to 0.34, 0.40 to 0.70 and 0.80 to 1.20. A battle's top is 2.46 units, its tallest block before the bands, so both maps keep the same proportions and the tallest stays about three quarters of a unit under a piece on flat ground.
- A heap takes its cell's level too: 0.85, 1.0 and 1.2 times as wide and 0.8, 1.0 and 1.25 times as high, on each map's own heap height.
- A level counts the start urban cells of the map, so urban and rubble neighbors count alike and a city's apparent density stays the same as its blocks turn to rubble.
- The tallest model still ends well under a hovering piece.

Blocks stand on a match's map and on the urban cells of a battle, never in the map proof, and never on a cell with a city name, an airport or a seaport, on rubble, or, on the world map, inside a piece's free circle. A city that a hex loses takes its block away, counted in cell order as the rubble is, and a heap of rubble lies on that cell instead, under the same rules. A cell with a city name, an airport or a seaport has no heap, and keeps its disk. The Urban blocks and rubble effect switches both, and a cell that shows a heap shows no rubble disk. Hints are sparse, low and muted, each in one color with its value varied by up to 8 percent and its sides darker (see Known Deviations), cast no shadow, take no click, never stand where a piece hovers, and show only on explored hexes.

**Where a block stands.** On the world map, blocks and heaps do not stand in a lattice. Each urban cell has thirteen slots: its middle, six on a ring at a quarter of its inradius and six on a ring at half, both turned by a hash of the cell's H3 text (`UrbanSlots`). A block takes one of them, at its hex's city turn, in an order from the hash, so that no two blocks' squares overlap, within a hex or across hexes, on land and clear of the hex's piece. A cell with a neighbor outside its strategic hex keeps its middle. A cell that finds no clear candidate takes its middle at the city turn. Where cells are close, a block and its heap are narrowed to at most 0.76 of the distance to the nearest neighboring cell, and a block that takes its middle for want of a clear slot to at most 0.707 of it (the square root of one half), at which two such blocks cannot overlap whatever their hexes' turns. Places are chosen once, when the map loads, so a block never moves and a heap lies where its block stood, at its width.

**The city turn.** Every strategic hex with urban cells has one turn, 24 or 11 degrees west of north or 9 or 21 degrees east of north, picked by a hash of its H3 text alone, so every player and every reload sees the same one (`CityTurn`). North is measured at each hex through the map's frame. Every block of the hex takes that turn, so a city reads as built-up land, and the four angles never line up with a hex edge. Two neighboring hexes may differ. A block's footprint is a rectangle inside the square of its slot: the short side is 0.6 to 1.0 of the long side and runs along the turn or across it, both by the cell's hash (`UrbanFootprint`). A block of the high level has a stepped top: the full footprint to 72% of its height and 62% of it, centered, above, at the same total height. A heap of rubble keeps a turn of its own, so ruins read as disorder. A heap keeps its height, and may spill slightly onto a neighbor in a dense city, which reads as scattered debris.

**Streets.** Every cell that was urban at the start of a match, standing or lost, has a faint paved tint and a grid of dark street lines on its ground, on a match's map at every distance and on a battle's map, on the cells of explored hexes. That includes cells with a city name, airport or seaport disk, and never water. The mesh is clipped to each cell's real outline, so a city shows its true shape, and it is one grid for the whole hex, anchored at the hex's middle and turned to the city turn, so lines run straight from cell to cell and parallel to the blocks (`StreetGrid`, `street_grid.gdshader`). A line stands every 0.5 of the cell spacing (0.2 of a battle cell's spacing in a battle) and is 0.045 of the cell spacing wide, never under one pixel while it shows. The lines are `#3A3C40` at 85%, full where their spacing is 6 px or more on screen and gone at 3 px; the tint, `#D9D3C6` at 32%, stays at every distance. Both are flat color in every palette, lie just above the ground at every relief setting, and are drawn under the hex edges, borders, home dashes, selection ring, walls, order lines, blocks, heaps, disks and pieces (`StreetSizes`). A rubble cell keeps them, so a heap reads as a former city.

A battle's blocks are not narrowed, because its cluster's blocks already stand apart. Its cluster stays centered on its cell, turned by the cell's hash, and the hash deals its six places to its six blocks. All six blocks of every cluster take the city turn of the hex being fought over, and are rectangles by the same rule. The heaps of a cluster keep their own turns.

As in the reference, only an explored hex has its terrain color. A hex is unexplored when fog is on and this seat has never seen it.

| Hex | What shows |
|---|---|
| Explored | Its full terrain color, whether or not this seat sees it now. There is no gray fog |
| Unexplored | A neutral gray land with fine dark dots, and a dark blue sea, lighter than the explored one, with the relief on both, and nothing else that tells its terrain: no hints, no airport, seaport, city or rubble marks, no fortification walls, and no terrain chip in the selection panel |
| Both | Light from a low, warm sun with softly blurred shadows, and at the close and closest views a faint contact shading where ground meets ground (valleys and the feet of trees), with the palette's colors unchanged on flat ground. The thin hex edge, the territory borders and home lines that this seat may know, and the selection outline |

With fog off, and while observing every side, every hex is explored. The shape of the water comes from the elevation data's water mask and not from the terrain classes, so it shows on unexplored hexes as a base map's does.

Faint ripples move over the sea at the nearer views (`SeaRipples`): the shader reads one gray noise texture twice, at two scales that drift in opposite directions, and varies the sea's brightness by up to 14% with it. They run at full strength up to 60% of the map's largest camera distance and fade to nothing at 75%, so the global map's wide view has none, because it has no drawing time to spare, and every region opens with them. The minimap has none. The reference has no ripples. They are the user's decision (see Known Deviations).

Each terrain class has a ground material, a pattern that varies the cell's own color around the class's palette color (see Known Deviations). It shows at every distance, fades into its mean at the far views by the texture's mipmaps, and is left out of an unexplored hex, the ground off the map and a hex while T hides the fill. The pattern repeats a whole number of times across a wrapping map's width, so it shows no seam at 180 degrees.

Sea within a quarter of a hex (2.5 world units) of land is lighter: it mixes toward `#3C7BA0` by 0.35 times (0.45 in the Classic palette) the square of how close it is to land (`SeaLook`), on explored and unexplored sea alike, so the open sea keeps its colors. A battle gets the band too.

A faint glint of the sun, a narrow highlight on the ripples' slope, shows at the nearer views: full up to 35% of the map's largest camera distance and gone at 50%. The highlight is added as emission and the water's roughness and specular stay as they are, so the sea's colors away from the highlight do not move.

Gentle waves move the sea at the closest view: three sines of 2.3, 3.1 and 4.7 units, at most 0.12 units high in all, raise and lower the water's vertices and tilt its shading, full at camera distance 26 or nearer and gone at 36. They fade out where the water share falls from 0.6 to 0.5, so the coastline stays on flat water, picking ignores them, and pieces and lines keep their places. On a world that wraps each wave repeats a whole number of times across its width, so the mesh does not crack at 180 degrees. A mesh coarser than 0.29 units gets the waves in its shading only. The reference has none of the shallow band, the glint or the waves.

A faint haze grows from the middle of the view to its top, where the ground is about 1.5 times as far from the camera as in the middle (`MapHaze`): the ground, the sea, the lines and the hints move toward `#B9C8D6` by 0 at a distance equal to the camera's distance from its target, rising by a smoothstep to the haze's strength at 1.6 times that, and the strength goes from 0.03 at the nearest view to 0.10 at the widest (0.05 to 0.16 in the Classic palette). The pieces, names, hex labels and icons, the airport, seaport and city marks, order and sight lines and the playback keep their exact colors, and so do the territory borders, home dashes and the selection, which the terrain shader draws by emission. There is no gray fog (see the table above): this is a distance haze and not fog of war. The map's own shaders draw it and not the engine's fog, because the engine's fog would tint the seat colors too. It is the user's decision (see Known Deviations).

### Territory

Borders show who controls a hex. The hex itself is never tinted. The rules are the reference's (`resolveOwnershipBorderStyle`, `drawOutlinedHomeRegionOwnershipBorders`):

- **Controlled hex.** A hex whose controller this seat knows has its whole outline in the controller's map color. The line is three times as wide as the normal hex edge and at least 2.7 px.
- **Home hex.** It always has a solid outline with a dashed line inside it. The outline shows the controller, and is gray (`#b0b0b0`) when nobody controls the hex or this seat does not know who does. The dashed line shows whose home it is, in that seat's map color, or `#222222` when two or more homes share the hex.
- **Neutral hex.** A hex that Neutral holds has its outline in `#1F1F1F`. On a home hex the dashed line keeps the home's color.
- **Any other hex** keeps the normal thin edge.

The middle of the dashed line lies 1.5 border widths inside the edge of the hex. Its dashes are cut evenly around the hex, so a hex has a whole number of them and they stay on the ground when the camera moves.

### Units

Each hex with units shows one hovering game piece (`UnitPiece`, `PieceGeometry`), a stack of round layers in its owner's color that stands level over the hex. A layer is 0.19 of the piece's radius thick with a chamfer on top and a shallow groove near the bottom, so that two layers read as two disks. The radius is 2.0 units on a hex 10 units across, on every map and in every battle.

- **Lift, stalk and foot.** The underside of a piece is 3.2 units (1.6 radii) above the ground, or the water, at the hex center, whatever the relief around it and however tall the stack. A thin vertical stalk in the body's color runs from the center of the hex to the underside, with a small ball at its foot on the ground.
- **Top face.** A cream (`#EFE6CF`) ring runs round the top face and the unit symbol is drawn flat in cream on it. Neutral's pieces are `#141414` with `#D9D9D9` rings, symbol and digits, and a pile of two or more owners is gray (`#b0b0b0`) with `#222222` ones.
- **Light.** Pieces are lit by the map's sun and ambient light as matte painted objects, so the top face reads as the side's color and the sides of the layers are darker. They cast no shadow from the sun.
- **Ground shadow.** A soft round shadow, 4.6 units across and darkest at its middle, lies on the ground or water under the piece, centered on the hex, so it shows where the piece stands. It is not cast by the sun, it fades with a last-seen piece, and no switch turns it off.
- **Layers and the count tab.** A piece has one layer for each unit, up to 20. A piece of two or more units has a count tab, a small disk at the viewer's upper right, on the rim of the stack, with its middle level with the top. It shows the true count in cream digits that lie flat on it, also when there are more than 20 layers' worth.
- **Selected layers.** The layers stand for the units in the order of the stack callout's rows, the first row on top. The layer of each selected unit has a thin band of selection gold round its rim (`LitLayers`). Only the first 20 rows have a layer, and a selected unit past them lights the bottom layer. Last-seen pieces and other sides' pieces have no band.
- **Cracks on damaged units.** With step losses on, the disk of a damaged unit is cracked, and a whole unit's is not. A unit that can take one more hit has two or three short cracks from the rim, 30 to 60% of the way to the center and partway down the side. A unit that the next hit destroys has five or six, 55 to 100% of the way in and down the whole side or most of it, most with a short branch, and a chipped notch in the rim at every other one. Each level has four fixed patterns, and a unit's pattern, its turn about the axis and its slip come from a stable hash of its ID, so it always looks the same. Every damaged disk is cracked on its side wall, and the top disk also across its face, under the ring and the symbol. A heavily cracked disk below the top sits 0.09 of the radius to the side, with its band, so a worn stack looks as if it is coming apart. Remembered pieces and the pieces of sub-units in battles show no cracks. The disks follow the order of the stack callout's rows (`PileDamage`, `CrackMesh`).
- **Marker tab.** A hired unit puts a second tab at the bottom center, on the near rim, with `¤`. It is the only marker a piece carries.
- **Turning.** The whole piece turns about its upright axis with the camera, so the symbol stays upright, the count tab stays at the upper right and the marker tab at the bottom. It never tilts.
- **The symbol.** A pile shows the symbol of its top unit. A pile of two or more unit types shows the mixed symbol.
- **The order of a pile.** Units are ordered by owner (this seat, then the other seats in seat order, then Neutral), then by type (naval, air, armor, infantry, missile), then by name. The first unit in this order gives the symbol. The layers follow the stack callout's order instead (Selected layers above).
- **Hired units.** A pile that holds a hired unit also shows the marker tab. A view tells a seat only about its own hired units. A replay of an Electron recording marks those of every side, as the reference does for an observer.
- **Units aboard.** A unit aboard a carrier counts in its hex, its layers and its count tab, and has no piece of its own.
- **Last seen.** An enemy that this seat saw earlier and cannot see now is a see-through piece at its last known hex: 50% opaque one turn after it was seen, 30% after two turns, and gone after that. It also goes when the hex is seen again.

The symbols are the owner's own set of December 26, 2026 (`AgentWars.Godot/Assets/Units`), which replace the reference's `static/units/*.svg` and are drawn flat. Each file's `<metadata>` holds its content credentials. A human seat's symbols are not mirrored, the way the reference draws its one human. Every AI seat's symbols are mirrored, and so are Neutral's. The direction comes from `SeatSummary.Kind`, so it is the same for every client, while playing and while observing. Last-seen pieces and the tokens on dice chips follow the same rule. The selection panel's symbol and the mixed symbol are never mirrored.

### Airports, Seaports and Cities

**Normal view.** Each explored hex that has any airport shows one airplane (`#E8EEF6`, outline `#1A1F28`), and each that has any seaport shows one anchor (`#6EB6F0`, with the airplane's dark outline `#1A1F28` outside its fill, at the owner's request (December 24, 2026), where the reference has a thin pale outline and a thin dark rim). There are no counts and no city mark. The airplane is 16.5% of the hex's width, a quarter smaller than the reference's 22% at the owner's request (December 24, 2026, `InfraGlyphs.AirFactor`), and the anchor 1.03 times that. A lone glyph has 1.2 times the area. A pair is shifted a tenth of the width along the diagonal, the airplane to the upper left. The glyphs face the camera, with their center 14% of the width above the hex's center.

**Close view.** When the hex in the middle of the view fills 80% of the view, until it falls to 70%, the marks move to their own cells at 1.2 times the area. An airplane or anchor stands on its cell, a yellow disk (`#F5CC00`, translucent black rim drawn under it, so that the disk and the lost-city disk show their own colors) on each other cell that has a city name, urban or not, and rubble on the cells that were lost. Where the camera cannot zoom in that far, the limits are 90% and 79% of the largest fill that it reaches (`CloseViewGate`). On a regional map a hex fills at most about 43%. The gate measures the hex in the middle of the view, as the reference does, and uses a span of at most 26.5 units for it, because the map stretches hexes near the poles up to 30 times. For an ordinary hex this means on at camera distance 22.2 or nearer and off at 25.3 or farther, so the wheel always ends in the close view. `view=closest` opens the camera at its nearest distance. The same switch shows state borders, roads, railways and city names.

A hex whose build panel stands, or offers the popup, moves its airplane and anchor to the far side of the hex, away from the panel, and they move with the camera's turn. A black panel that is too small to show leaves them in place.

### Hex Codes, Build Panels and Status Icons

Hex codes and status icons are written on the hexes as text and pictures that keep their size on the screen, above the ground, the grid and the place names and below the pieces, the order lines and the playback (`MapDrawOrder`). Production figures stand on build panels in the world. Place names keep clear of all of them: the screen box of each code, icon and panel goes to the names, which move off it by the reference's steps or are left out.

- **Production figures.** Without the Production tab or T, only the hexes that this seat holds show one, even a hex with no capacity (`0`), and so do the hexes where the seat can only hire. A hex with no queue shows its capacity. A queue that cannot build shows `N / ∞t`: its hex is not occupied, a fortification queue has nothing left to fortify, or its unit type is at the cap. A queue with no capacity shows `N / ?t`, and any other shows `N / Nt` for the turns until its next unit. With the Production tab or T on, every explored hex of another side shows `N / ?t`, because a view does not carry other seats' queues. An unexplored hex shows only `N`.
- **Build panels.** Each figure is a leaned board on two posts, 4.32 units wide and 1.28 high, standing 3 units from the hex's center on the side toward the camera and turning with it, with a hammer sign as its icon and the figure in bold cream. It is filled with the side's color where it offers the build popup, and with that color mixed halfway toward white, with the same icon and a near-black figure, where it offers only hiring ([build-popup.md](build-popup.md)). It is black where it offers neither. Its board and posts cast the sun's shadow. A panel that offers nothing shows only where its hex is at least 30 px across. Panels show on the world map in every mode, and never in a battle.
- **Status icons.** The Weather tab shows the weather of every hex, explored or not, when the match applies weather (see Known Deviations). The Tech tab or T shows a Basic or an Advanced icon on every hex that was printed with a city, explored or not, when the match awards a tech tier. A hex with both shows the tech icon and then the weather icon side by side, 2 px apart. An icon is 1.5 times the text beside it, so 15 px, or 16.5 px on a hex with no unit and no airport or seaport.
- **Bands.** Icons sit above the hex's center, 24% of the hex's width away.
- **Hex codes.** While T is held, each hex shows its code at its center, at 0.75 of 16.5% of the hex's width, kept between 10.5 and 17.25 px. A hex smaller than 48 px shows none.
- **Label edges.** The black text of a hex code has a thin white edge, an eighth of the font's height (2 of 24 font pixels). The reference strokes its labels 1.25 px wide on a 10 to 11 px font, so its edge outside the letters is about a twentieth of the height. A thicker edge, as the port had before (a sixth), washed the black fill out to grey on snow. The edge stays at an eighth, a little wider than the reference's, because the lit sea behind a code is dark and a thinner edge lost the code there.
- **T** also hides the terrain's fill and leaves the grid, the territory borders and the sea.

### Fortification Walls

A fortified hex has a low, solid wall standing inside its border, lit and shadowed like a piece. Every vertical face is one stone gray (`#8E8A83`), flat and lit, so the wall reads as masonry. Its tops are the controller's map color, `#1F1F1F` for Neutral, or gray (`#b0b0b0`) when this seat does not know the controller. The wall has four levels, by the share of the hex's intact city that is fortified: 1 at 1 to 25%, 2 at 26 to 50%, 3 at 51 to 75% and 4 at 76 to 100%.

| Level | What stands | Bastions, high and wide | Curtain wall, high |
|---|---|---|---|
| 1 | A bastion at each corner, with nothing between | 0.24 R by 0.20 R, each arm 0.15 of its edge | None |
| 2 | The same bastions, joined all round | The same | 0.15 R |
| 3 | Taller, wider and longer bastions | 0.46 R by 0.32 R, each arm 0.19 of its edge | 0.15 R |
| 4 | A taller wall between them | The same | 0.34 R |

R is the piece radius (`WallDimensions`). The curtain wall is 0.10 R wide. Both follow a wall line that is the hex's outline drawn to 0.90 of its size, from the hex's real corners, so the border shows outside the wall, two fortified neighbors each have their own wall, and a pentagon has five bastions. A bastion is one bent piece with sharp corners and flat ends. A wall follows the terrain along its length, with a level cap across its width, and starts 0.10 R below the ground so that no gap shows on a slope. Walls take no click, do not turn with the camera, and have a fixed world size at every zoom, so at the farthest view only "fortified or not" reads. An unexplored hex has no wall. In a battle every fortified cell has a level 4 wall, hidden while T is held.

### Weather

The map draws each hex's weather, as the weather layer and the hex tips know it: rain, snow, heat or mild. Every hex draws it, explored or not, as the weather icons do. A battle's whole map takes the weather of the battle's hex for its strategic turn. The new-game screen's preview draws none.

**The ground.** A rain hex is darker (66% of its color) and glossy, with a pale sheen that grows toward grazing angles, and it reflects nothing, by the owner's choice. A snow hex is covered in snow on ground that is flat or nearly so: none on a slope of 37 degrees or more, all of it up to 20 degrees, with a ragged edge between, at 85% of full white. A battle's map is mostly flat ground seen close, so its snow is 55% of full white and the terrain's color shows through, by the owner's choice (`WeatherLook.BattleSnowCover`). A heat hex takes a warm cast. Water takes the rain and heat treatments and no snow. A treatment stops at its hex border, two neighbors of the same weather join with no seam, and the hex edges, borders, home dashes and selection ring are drawn over it unchanged.

**The models.** The pieces' bodies, rings, tabs, stalks and feet, the build panels' boards and posts, the sides and tops of the fortification walls, and the trees, blocks and other terrain hints are darker (80%) and glossy in rain, with the same sheen as the ground. In snow, patches lie on the faces that look up. On a face with a symbol or a number, the top of a piece and of a tab, snow lies only at the rim and leaves the middle clear, and the leaning face of a panel gets none. Symbols, digits, panel text, flights, wrecks, marks and the gold of a selection are unchanged, and heat does not touch models. The tops of the walls take no snow, so that a wall keeps its color and outline in a snow hex.

**The cloud.** Over rain and snow hexes hang two patchy, see-through sheets of unlit cloud, 1.15 and 1.45 piece radii above the ground: a slate gray for rain, darker than the wet ground so that its patches read as shade on it, and pale for snow and thinner there. The sheets fade out before the border of their weather, join across rain and snow with no seam, drift slowly at the closest views (and hold still under Reduce motion), and are at 15% from the farthest view and full once no more than 7 hexes lie across it. The cloud hazes the ground, the lines on it, the hex edges and the territory border. The fortification walls draw as if the cloud were not there, and pieces, build panels, symbols, the airport, seaport and city marks, names, order lines, the gold selection ring and the playback draw over it. The selected hex is kept clear of it. A disk's fill is drawn over the cloud with its rim and picture, so it also covers a road or other ground line under it, as they already did. The Clouds switch hides it ([settings.md](settings.md)).

**Falling rain and snow.** At the closest views rain streaks and snowflakes fall in their own hexes, from 3.5 piece radii to the ground: thin pale streaks at a slight slant, and soft white flakes that sway. They fall past and in front of pieces and panels and under order lines and the playback. They begin to show when the camera is about 86% of the way from the farthest view to 7 hexes across, and are full at 7. Reduce motion hides them, and so does the Falling rain and snow switch.

**Heat shimmer.** At the same closest views the picture of hot ground wobbles a little, with waves that rise, at most a quarter of a percent of the view's height, and fading toward the heat area's border. Pieces, panels, names, lines, icons and the interface stay still. Reduce motion hides it, and so does the Heat shimmer switch.

**The zoom.** The treatment of the ground and models is at 75% from the farthest view and full once no more than 7 hexes lie across the view. A change of weather is not animated.

### Selection, Scale, Names and Lines

- **Hex edges.** A thin line of about 1.6 px, equally wide everywhere on the screen and at every zoom but the closest, where it grows with the hexes.
- **Selection.** Every ring on a selected piece, on its top face and on its tabs, turns selection gold, the layers of the selected units take gold bands, a gold ring lies on the ground under it and pulses slowly, and the piece lifts a little. The player's own piece under the pointer has a thin light outline at the rim of its top face. The selected hex has an outline in this seat's map color, 2 px wide on each side of the border, and wider close to the ground.
- **Scale.** A scale in metric and imperial units sits at the middle of the map's bottom edge, 12 px in.
- **Names and lines.** Place and city names, the coastline, national and state borders, roads and railways, as in the reference's `map-surface.md`. What shows at each zoom, the lines and the names are described below.
- **Orders and playback.** Lines, reach outlines, flights, shots, marks and dice chips are described in [map-overlays.md](map-overlays.md) and [resolution-playback.md](resolution-playback.md).

### What Shows at Each Zoom

The reference decides what to draw by its zoom level. The 3D map has no such level, so the camera's distance is turned into one for a map 1,000 px high (`MapZoom`), and the size of the window changes nothing. The close view is the switch described under Airports, Seaports and Cities above, which the code calls the detail view (`MapDetailLevel`).

| View | Lines | Names | Marks |
|---|---|---|---|
| Below zoom 4 | The coastline | Continents and oceans | An airplane or anchor on each hex |
| Zoom 4 and nearer | The coastline and national borders | Continents, countries, oceans and large seas | An airplane or anchor on each hex |
| Close view | The coastline, national and state borders, roads and railways | Countries, states, large seas, small waters and the cities of explored hexes | Marks on their own cells, yellow disks and rubble |
| A battle | Every line, always | Every name, always | Every mark, always |

The reference has one switch for roads, railways, state borders, city disks and names, the cell marks of airports and seaports, and the urban and rubble fill: its detail view, on when the middle hex fills 80% of the view and off below 70% (`shouldRenderTacticalHexes`). The port copies that switch (`CloseViewGate`, `MapDetailLevel`), so each of those features shows where the reference shows it, mapped onto the camera's distance, and a battle is always at the detail view. The list of exceptions is under Known Deviations, The Map's Own Look.

Zoom 4 is distance 141 or nearer on the global map. Most regions are at zoom 4 at every distance, and the widest, such as South America and Eastern Europe, reach it a wheel step or two in. The close view takes the last two wheel steps. Disputed borders show with their own kind.

### Lines on the Ground

Each kind of line has a narrow core over a wider outline of a contrasting color, so that it reads on every ground and can't pass for the grid or a territory border. Widths and dashes are screen pixels at every zoom, the width is that of the whole line, and a dash cuts only the core (`GroundLineStyles`). The table gives the default palette. The Standard palette draws both borders' cores in slate `#33414F`, with the state border's core solid and its outline at 85%.

| Line | Core | Outline and width | Dashes of the core |
|---|---|---|---|
| Coastline | Pale blue `#A8D4EA`, 1.5 px | Dark blue `#0C2740`, 3.4 px | None |
| National border | Dark plum `#2A2140`, 2.2 px | Cream `#FFF6DC` at 80%, 4.8 px | None. A disputed one has dashes of 2 and gaps of 4 |
| State border | Dark plum at 95%, 1.1 px | Cream at 60%, 2.6 px | Dashes of 4 and gaps of 3, disputed or not |
| Road | Cream `#FFF3C8`, 2 px | Dark brown `#3A2410` at 90%, 3.6 px | None |
| Railway | Cream `#FFF3C8` (white in the Classic palette), 1.3 px | Near-black `#15171A`, 3 px | Dashes of 5 and gaps of 6 |

The terrain shader draws the coastline where its own sea meets land, at every zoom. The other lines are ribbons that follow the relief. National borders are made for the whole map when it loads. The border pack holds the whole world, so a line that leaves a regional map through the far side of the world is cut there, and no straight piece of it crosses the map. State borders, roads and railways are cut into tiles that a worker makes when the camera is within distance 36, nearest first. A battle asks for its tiles at every distance, because its camera works in the battle's own, larger units and a battle always draws every feature (`LineTileScheduler` takes its reach as a value). At most 60 tiles are kept, and the map stays in its loading state while a tile that the view shows is missing.

The road pack keeps Natural Earth's ferry routes as roads, because its rows carry only a kind and points, so a road also crosses the sea, such as the straight line from Le Havre across the Channel. The reference reads the same pack and draws those rows too.

From the bottom, the lines lie in the order of the coastline, state borders, disputed state borders, national borders, disputed national borders, roads and railways. All of them lie under the hex edges, the territory borders, the home dashes and the selection outline, with one exception: where a national border meets a side's territory border, the national border lies over it (`MapDrawOrder.LiesOverTerritoryBorders`). The hex edge, the home dashes and the selected hex's outline still lie over the national border.

The minimap shows none of these lines, and a battle's map has no coastline and no borders. A battle draws its roads, railways, city disks and names, airports, seaports, urban blocks and rubble at every distance, where the world map draws them at its close view only. A battle's urban cell shows a ring of six small blocks, or six heaps of rubble, around its middle (`BattleCityCluster`), each 0.12 of a cell wide (`HintKinds.BattleBlockScale`), because a block of the world map is sized for a cell that is a small part of a strategic hex, and a battle's cell is as wide as that hex. The ring leaves the middle clear for the unit piece, and the tallest block stays under the piece. A battle's city disk is half the world map's share of its cell, so that it leaves room for the blocks.

### Names

Continents, countries, states, oceans, seas and small waters are written as the reference writes them, from the name pack (`basemap/vectors/map_labels.json.zip`). Its zoom table, styles, limit of 150 land names, placement, nudging and water settling are ported (`PlaceNameRules`, `PlaceNamePlacement`, `PlaceNameNudge`, `WaterNamePlacement`). In the close view, the names of the cities of explored hexes join them, at 14 to 23 px by the hex's width (`CityNamePlacement`).

- **Look.** Each name is a label of fixed screen size that stands on the ground and faces the camera, in Noto Sans, the reference's font. It is drawn at twice its size with a halo of the same width, so it stays sharp. Land names are dark, and sea names are light on a dark halo. Measured on the screen, the dark names on land have a contrast of 6.2 to 7.1.
- **What lies over what.** Names lie over every line and every airport, seaport and city mark. Only the hex codes and status icons, which names keep clear of, the build panels and the unit pieces lie over them.
- **Placement.** A worker places the names, at most once in six frames while the camera moves. A name keeps its anchor from one placement to the next, so it does not jump. A place name that would touch a city name, or a hex code, status icon or build panel, moves by the reference's steps, or is left out when no place is free.
- **The T key.** While T is held, the city names hide so that the hex codes can show, as the reference swaps them. The lines, the yellow disks and every other name stay.

### Camera

The camera is tilted 55 degrees up close. From 120 world units out it rises smoothly until it looks straight down from 200 units on (`CameraPose.TiltAt`), so the widest views show the map evenly and the observer's frame can hold sides spread far apart. No setting changes the tilt. Drag pans, the wheel zooms toward the pointer, Shift-drag zooms to a box, and Q and E turn the camera, which keeps the zoom except at the global map's widest views. The global map scrolls east and west without end, and its zoom stops before the ends of the world come into view: farther out at the usual rotation, where the view reaches east and west by the window's width, than at a turned one, where it reaches by up to its diagonal, so turning the camera there brings it in. It ends visibly at the north and south. A regional map can be seen whole. The zoom limits follow the window's shape.

**Opening view.** A match opens centered on this seat's infantry and armor, or on any of its units when it has neither, as the reference does: the whole map is fitted into the window and the view then zooms in one level. The fit ignores the tilt, with a fifth more room, so that a hex is about 60 px wide on a window of 1,280 by 720, and it stays inside the zoom limits, so the global map opens at its widest zoom. A match that observes every side opens on the box around every unit, fitted as described next, at once and without a glide: the reference opens it on the whole map, which the global map here cannot show. When an observer's next turn starts by itself, the camera fits every visible unit and three hexes of ground beyond it on every side, as far as the map reaches. A battle that an observer watches does the same after each beat, and so does Follow units in a replay. The fit takes the box of the units' whole hexes over the narrowest run of longitude, as the reference does (`UnitFits`), pads each side by three hexes, and projects that box through the tilted camera (`OutlineFit`), so its near corners stay on the screen too. It fits the box into the part of the window below the top bar and left of the console, and keeps each unit's hex out from under the panels that float over the map, the minimap with its tabs and legend and the message dock (`MapCovers`, `CoveredParts`): the padding may lie under them, a unit may not. A box wider than the widest zoom allows, such as sides spread around the global map, gets the widest zoom, placed where the fewest unit hexes fall outside the view or under a panel and, among such places, where the room left is shared evenly between opposite edges. `view=`, `look=` and `turn=` change this ([launch options](../../AGENTS.md#running-the-map)).

**Home** glides back to the opening view. With Reduce motion on ([settings.md](settings.md)) every glide jumps to its end at once.

**The camera glides.** A wheel step, and the plus and minus keys, ease the zoom over 0.18 seconds, and the ground under the pointer, or under the middle of the view for the keys, stays where it is all the while. A step during a glide adds to where that glide was going, so quick steps add up. Home, the end of a Shift-drag, the fit to units, and a press on a Build or Forces row or Next idle unit glide for 0.45 seconds, easing in and out, by the shortest way across the date line and the shorter arc of a turn. A drag, the arrow keys and the start of a Shift-drag stop a glide where the camera is, and Q and E turn it. The opening view, the return from a battle and the console's move stay instant, and a drag stays locked to the pointer with no inertia.

**While the next turn starts by itself.** Once each turn, the camera glides to the box around the visible units, as in the opening view's fit, within the same limits.

**The console.** When it opens or folds, the middle of the view moves to the middle of the map area that is left, at the same zoom.

## Inputs and Responses

- A press is tested against the solids of the pieces first, their layers and tabs, then the ground, because pieces hover. A press on a piece counts as a press on its hex, and the nearest piece along the ray wins. Last-seen pieces are not picked.
- The press goes to the selection rules in [selection-model.md](selection-model.md) and the order rules in [order-lifecycle.md](order-lifecycle.md). The keys and the wheel are in [input-map.md](input-map.md).
- A panel that offers the popup takes its own clicks, and a click on it never picks a hex. It takes a click only where no piece, no other panel and no ground, such as a ridge, is nearer along the ray. The other mouse buttons and the wheel act as on the map. A click on a black panel acts on the map as if the panel were not there.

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
- Nothing stands where a piece could be: trees leave the middle of a forest hex free.
- A mesh whose shader moves it, and every multi-mesh, has its own bounding box, so nothing is culled while it is on screen.
- No mesh, material or node is created per frame. They are built when a view arrives or when a line first shows, and then only moved, recolored or hidden.
- Turning the camera keeps the zoom, except at the global map's widest views, where a turned view reaches farther east and west and the camera comes in.

## Strategic and Tactical Differences

The strategic map and the battle map are built, for a battle that an observer watches and for one that a player fights. The battle map has its own camera of the same kind, and a glide from the world camera brings it in. The world map stays loaded and covered while it shows.

## Several Humans

Territory borders and the "You" marking use this seat. Another seat's selection and orders are never drawn. A seat sees another seat's unit only where its own view sees it.

## Related Documents

- [../ux-specification.md](../ux-specification.md)
- [../architecture-v1.md](../architecture-v1.md), Map Rendering
- [../ui-style-guide.md](../ui-style-guide.md)
- [selection-model.md](selection-model.md)
- [input-map.md](input-map.md)

## Known Deviations

### The Battle Map

- **The camera glides on the world map while the battle loads,** and then the scene changes. The reference opens its battle map at once. The glide gives the load a short, readable lead-in on the 3D map.
- **A side with fog sees only its own share of the sub-units,** in the battle, in the force bar and in the playback. The reference's battles have no fog.
- **An observer's frame shows three hexes beyond the units on every side,** on the world map and in a battle. The reference pads its box by three hexes shared between the two sides of one axis, and its flat map then fits the box exactly. On the tilted map that left units near the bottom and the corners off the screen, so the owner asked for all visible units and three hexes beyond (December 27, 2026). The box is fitted through the real camera into the part of the window that the top bar and the console leave open.

### The Map's Own Look

- **Urban cells are 3D blocks at every distance,** where the reference fills the cell with a hatch at its detail view only. The blocks are the 3D map's own look, and a city's standing and lost cells read together at any zoom.
- **Rubble is a heap of pieces,** in one of four shapes and squashed by the cell's hash so that heaps do not all look alike, where the reference fills the cell with cross-hatching. A cell with a heap shows no disk. The heaps show at every distance, as the blocks do. A cell that cannot hold a heap (a named cell, an airport, a seaport, or on the world map a cell inside a piece's free circle) keeps the brown disk, the size of a city's yellow disk at the owner's request (December 24, 2026), which shows at the close view with the other marks, and so does every lost cell while the Urban blocks and rubble effect is off.
- **Rubble is a lighter brown.** The heaps and the disks are a quarter lighter than the brown they first had, `#907466` where it was `#6B4533`, at the owner's request (December 29, 2026). The reference has no such color, only its hatched fill.
- **No block, heap or rubble disk lies on water.** The reference fills its urban and rubble cells on water too. Here blocks and heaps take a stricter water test than the other hints, and a wet cell shows no rubble disk, because the owner's rule is that blocks and rubble never lie on water (December 29, 2026). A lost airport or seaport keeps its mark, at the owner's request.
- **Streets and a paved tint.** The reference draws no streets. The overlay is the owner's choice (December 30, 2026), so a city reads as built-up land and rubble as a former city. Because it is a mesh over the ground and not ground paint, two shading differences from the design are accepted: the shadows of hovering pieces darken it less than the ground, and the pale tint lies faintly over snow and wet ground instead of under them, while the lines show over them at full strength.
- **Blocks stand in scrambled slots.** The reference draws no blocks. The thirteen slots are the owner's choice, to break the lattice of cell middles, the shared city turn, rectangular footprints, stepped tops on high blocks and warm concrete are the owner's choice (December 30, 2026), to read as a city and not as rocks, and blocks are narrowed where cells are close so that none collide (December 29, 2026).
- **Terrain models have levels.** The reference draws every hex of a kind the same. Here the models rise in three levels (the owner's decision of December 26, 2026). Because the levels come from the whole map, an explored hex at the edge of what a seat has seen can show by its height that unexplored neighbors share its kind. The owner accepts that, because terrain is fixed, is in every map pack, and the relief and water of unexplored hexes already show.
- **Fortifications are walls,** where the reference draws flat ticks on the hex edges, at the owner's request (December 29, 2026). The four levels stand as bastions and curtain walls in place of one to four ticks on each edge, their sides are stone gray and only their tops take the controller's color, by the owner's choice, and a battle's fortified cell has a level 4 wall where the reference draws four ticks on each edge.
- **Walls stay on the hex at the close view,** where the reference moves its ticks to the fortified cells, because the world view does not say which cells are fortified.

### The User's Decisions

- **The 3D map itself.** The tilted relief, the terrain colors and dark edges, the terrain hints, the pieces and the camera replace the reference's flat map, its paler fills and its flat markers.
- **Pieces grow at the far views.** A piece is 0.4 of a hex wide up close. From the close view's distance of 60 units it grows, step by step with the wheel, until it is 0.7 of a hex wide from 120 units out (`PieceGeometry.ScaleAt`), so pieces stay easy to tell apart on a wide view. Its underside keeps its height, so it does not drift off its hex, and the stalk keeps its size. A press, the stack callout and the dice chips follow the grown piece. The reference's markers keep one size in pixels. The owner asked for this on December 28, 2026.
- **The camera looks straight down at the widest views.** It keeps its tilt of 55 degrees up to 120 world units, then rises until it looks straight down from 200 units out (`CameraPose.TiltAt`). The reference's map is flat and seen from above at every zoom, so the far views now match it, and the observer's fit can use the whole window. The owner asked for this on December 28, 2026. The global map's widest zoom grew from 0.9 to 0.91 of the world on the footprint's longest line, which is as far as the 16 ground columns reach. What the columns limit is how far the view reaches east and west, so at a rotation of 0 the camera may stand out until the window's width, and not its diagonal, is 0.91 of the world (`CameraLimits.MaxDistanceAt`), about 0.91 of the world across a 1,920 by 1,080 window where it was about 0.8. The owner found an observer's frame of two sides around most of the world cutting off units in the east on December 28, 2026.
- **An observer opens on every unit.** A match that observes every side opens on the fit of every unit, as each turn's frame does, with no unit under the minimap or the message dock. The reference opens it on the whole map, which the global map here never shows at once, and its middle cut off sides that started far apart.
- **The camera glides.** The wheel zoom, Home, the box zoom, the observer's fit and the glide to a Build or Forces row ease over 0.18 to 0.45 seconds. The reference's map sets `zoomAnimation: false` and `inertia: false`, so it moves at once.
- **A rebalanced palette with ground materials.** Each terrain class has a material: a pattern between a dark and a light color whose mean, in linear light, is the class's palette color (`TerrainMaterials`). The dark color is the mean times one minus the strength and the light one the mean times one plus it, so flat ground, the legend's chips and the minimap keep the palette color. The patterns are straight functions of one tileable noise, so they average to the mean at far views and do not shimmer. The user chose stronger materials that visibly change the ground, which rebalances the palette that the short visual pass left as it was. The reference paints each class in one flat color. The classes stay at least 10 CIE76 units apart from each other and from the unexplored land, and a test holds that. The state border's cream outline went from 45% to 60% so that it still reads on the darker forest, mountain and wetland patterns.

  | Class | Before | Classic mean | Default mean | Pattern, strength (default, Classic), feature size |
  |---|---|---|---|---|
  | Arctic | `#D4E3F0` | `#D4E3F0` | `#E0E8EF` | Soft patches, 0.05, 0.08, 6 |
  | Coastal | `#A3BB86` | `#B9C49A` | `#C7CBA2` | Mottle, 0.08, 0.12, 2 |
  | Desert | `#DBAE5E` | `#D9B77A` | `#D5BC8C` | Streaks east to west, 0.10, 0.16, 3 |
  | Forest | `#4C8A43` | `#3E6B3A` | `#4C6E45` | Mottle, 0.20, 0.30, 1.2 |
  | Mountain | `#8A7B6A` | `#8E8376` | `#978E80` | Mottle, up to 10% darker on steep slopes, 0.14, 0.20, 1.5 |
  | Plains | `#86B05A` | `#A4B46C` | `#A9B87C` | Low fields, 0.12, 0.18, 4 |
  | Water (land in a Water hex) | `#A9BCCD` | `#A9BCCD` | `#B3C2CE` | Mottle, 0.05, 0.08, 3 |
  | Wetlands | `#62A383` | `#5E8F7A` | `#7D9F73` | Low fields, 0.18, 0.28, 2.5 |

- **A calmer default palette, and a Map palette setting.** The user called the map very noisy and, from side-by-side pictures of whole palettes, chose the one with fewer color families, Fewer, as the default on December 22, 2026. Plains, coastal, forest and wetlands are greens that differ in lightness, desert and mountain are earth tones, and there is no teal or purple. The ground materials, haze and hex grid are weaker than before, the hints take duller colors of the same families, the seas are a little lighter, and the railway's core is cream. The borders, roads, coastline and names keep their colors.

  The terrain classes keep at least 10 CIE76 units between them, and every palette passes the same relational tests: contrast of land and sea, each line readable on each ground, and each name readable on each ground. The reference's own terrain swatches are lighter and flatter than any of the palettes here, and the reference paints each class in one flat color.

  The Settings tab's Map palette row (Default, the palette with fewer color families, then Classic, Calm, Standard, Topographic, Nautical and Night) picks another, and it takes force at once on every map on screen, during a match included, as the reference applies a theme. A pick made while a map, a battle or a preview loads waits until the load ends, so no map is drawn half in each palette. `palette=<name>` overrides it for one run, until the row itself is picked again ([settings.md](settings.md)). Classic is the palette the map had before, Calm its softer form, and Standard the land hues and slate border ink of the reference's Standard theme on a mid-blue sea, darker than the reference's, because the sea names and the unexplored land need a dark sea. Topographic and Nautical are the reference's themes of those names built the same way: its default hex colors warmed toward the theme's land highlight, its border and name inks, and its sea darkened to a mid blue. Night is its dark theme: the wargame hex colors darkened, on its own near-black sea. The reference's serif place names are not ported, because the port ships one font. The relational palette tests moved a few colors from the reference's values, and each palette's comment in `MapPalettes` lists them: a lighter water hex, a coast ink of light blue, darker border cores on the two light themes, and on Night a darker Arctic hex, pale amber borders, near-white roads and lighter unexplored land.
- **Camera keys.** Q, E and Home are new. The zoom keys zoom on the middle of the view, and the wheel toward the pointer.
- **Darker water.** The reference's unexplored sea (`#A3C8E0`) is hard to tell from its land (`#F3F1EC`) on the lit map. Here unexplored sea, the ground outside the hexes and the minimap's sea are `#2C4F78`, explored sea is `#1B3A5E`, and unexplored land is the gray `#BAB8B4`, or `#7A8594` in Night (the Classic palette's seas are `#234870` and `#15335A`). Unexplored land and sea differ by at least 2 to 1 in lightness, and by hue. The explored sea is dark enough that the darkest seat colors show on it. `TerrainPaletteTests` checks the contrast of the colors.
- **The direction of symbols.** With several humans, all of them face the human way, and a match with only AI seats mirrors side 1 too. The reference has one human and mirrors every other owner.
- **Hovering pieces instead of coins.** The reference's marker is a flat circle with a number beside it. Here a unit pile is a lit, level game piece that hovers over its hex on a stalk, with a layer for each unit, its count on a tab and its marker on another, and it turns with the camera (the owner's decision of December 26, 2026).
- **Cracked disks** are not in the reference. The owner chose them to show step losses.
- **What each marker state looks like on a piece.** Selected: gold rings on the piece, gold bands on the selected units' layers, the pulsing gold ring on the ground and a small lift, where the reference draws a gold ring round the marker. Under the pointer: the port's own light outline on the top face. Last seen: the whole piece, its stalk and its shadow see-through, at the reference's opacities. Lost: a piece without stalk or shadow that leans toward the camera, flashes, shrinks and sinks. Flying: the whole piece follows the arc and its shadow stays on the ground below. Hired: the marker tab with `¤`, the reference's sign for credits.
- **Light and water.** The sun is a little lower and warmer than before, faint ripples move over the sea at the nearer views, the sea along coasts is lighter, a faint sun glint shows at the nearer views, gentle waves move the sea at the closest view, and a faint haze lies toward the far edge of the view. The reference has none of these.
- **Lines under the hex marks, names over the lines.** Coastlines, state borders, roads and railways lie under the hex edges and territory borders. National borders lie over the territory border where the two meet and under the hex edge, because on the Rhine the national border was hard to see under a crimson territory border. Every name lies over every line. Each kind of line has a light and a dark part of its own, with the reference's styles only as a guide (see Readability below).
- **A thin anchor outline, and an airplane of the same size.** The anchor's pale outline lies outside its blue fill and is thin, because a thick one made the anchor look white. Its picture has a smaller margin, so that the anchor shows at about the airplane's apparent size. The airplane keeps its own thin dark outline.
- **What shows depends on the size of a hex, not on the window.** The reference's zoom table is used for a map 1,000 px high (`MapZoom.ReferenceHeightPixels`), and the close view switches by the size of the hex in the middle of the view (see Airports, Seaports and Cities), so the same camera distance shows the same lines and names in any window.
- **Weather icons on the whole map.** The reference writes a weather icon only on a hex that the viewer has explored. Here the Weather tab writes one on every hex. It is the user's decision, and it reveals nothing hidden, because weather follows from the map and the month. The hex tooltip still names the weather only on an explored hex, as in the reference.
- **Weather on the map.** The reference shows weather only as icons, in the weather layer and in tips. The owner asked for weather on the map itself: the ground treatment and the effects of the Weather section above.
- **Known controllers.** Every seat knows the current controller of each hex that it has explored, so borders also show out of sight. The reference shows its human only the hexes in sight and the homes ([../multiplayer-v1.md](../multiplayer-v1.md), Fog of War and Views).

### Readability on the Tilted, Lit Map

- **Colors that tell a seat are not lit.** Borders, home dashes, the selection outline and the selection ring are drawn without the sun and sky. Lit, the teal `#115E59` showed as about `#3F8580`. Pieces are the exception: they are lit, so that they read as solid objects (the owner's decision of December 26, 2026).
- **Borders are 85% opaque,** where the reference has 75%, so the seat's color holds on bright ground.
- **Home dashes are wider.** They are 0.6 of the border's width with dashes of 3.8 and gaps of 1.7 times their own width, where the reference has 0.5, 2.6 and 1.8. They have no casing, as in the reference: a white one broke up into specks on the sea.
- **Anchors have a thin pale outline inside a thin dark rim.** The reference's dark outline alone vanished on the dark sea. Its thickness is the user's decision, listed above.
- **Unexplored land is gray with fine dots,** where the reference's base map is pale. Once the map drew weather, a pale unexplored hex read as snow, so the user asked for a look that contrasts with it. The dots are 0.14 world units in radius and 0.8 apart, fixed to the ground, and fade to their mean tone where they are too fine to draw. They lie over the weather, and snow lies only a quarter as thick there, so a snowy unexplored hex still reads as unknown. Clouds and falling snow draw over it as over any hex. The ground off the map looks the same. The minimap shows the gray without dots.
- **Unexplored hexes have a gray edge** a little darker than their land.
- **Land inside a hex of the Water class** has its own color. The sea is drawn from the elevation data, which has land in some of those hexes, and the Water class's blue made Antarctica look like sea. Equatorward of 58 degrees that land takes the Coastal color, and poleward of it the pale gray-blue of the Water row in the palette table above (`#B3C2CE` by default, `#A9BCCD` in the Classic palette).
- **Pale hire signs.** A hire-only build panel is the side color mixed halfway toward white, with its figure in near-black `#141414` and the same hammer sign as a build panel, at the owner's request. Cream would almost vanish on the pale face.
- **Sand-colored dunes.** The default palette's dunes are `#C4A06A`, the desert ground's hue and saturation 10 points darker, at the owner's request. The earlier dull brown read as grey shapes on the sand. Their sides and lines stay at half the color, as below. The other palettes' dunes were already a deeper tone of their deserts and are unchanged (`MapPalettesTests` checks every palette).
- **3D models have dark sides.** The reference draws flat marks. At the owner's request every urban block, heap of rubble, rock, dune and ice floe, on the world map and in a battle, has its sides drawn in 50 percent of its own color and its top in the full color (`hint_lined.gdshader`), so the models read as shapes on ground of a similar color. An outline drawn as a larger dark shell looked like an offset shadow close up, so the sides carry the dark color instead. Trees, grass and reeds keep their full color, because their blades and steep cones are nearly all side (`HintKinds.ShadesSides`), the owner's decision of December 24, 2026. The deciduous trees' round crowns keep it too.
- **The models with sides carry lines.** At the owner's request (December 26, 2026) every real edge of an urban block, heap of rubble, rock, dune and ice floe has a line about one pixel wide (`hint_lined.gdshader`, `HintEdges`). A line is half as bright as the face it outlines, the darker one where two faces meet, so a top's open edge is at 50 percent of the model's color and an edge with a side at 25 percent, under the same sun and haze as the faces. The diagonal of a flat face has none. The lines fade out as a model's largest side shrinks from 12 to 6 pixels, so far views do not turn into dark specks, and the Terrain hints and Urban blocks and rubble switches hide them with their models.
- **Each effect can be switched off on the Settings tab.** The reference has no such switches. Here Settings, the Settings tab, MAP EFFECTS has a box, labeled with the effect's name, for terrain hints, urban blocks and rubble, shallow water, sea glint, waves, shadows, ambient occlusion, ground materials, haze, mark motion, lost pieces, route flow, clouds, falling rain and snow and the heat shimmer, for a slow computer or a calmer look, and each applies at once ([settings.md](settings.md)). The `effects-off=` launch option still wins for a run.
- **The coastline has its own colors and a dark outline.** The reference draws `6D8EA6` at 1.5 px, which has a contrast of 1.17 with the sea and the pale land here. The line follows the sea as the map draws it, so it can't disagree with it, where the reference draws its own coast data. Its colors and widths are tested to read on all eleven ground colors (`GroundLineStylesTests`).
- **National borders have their own colors and are wider.** The reference draws `4E6273` at 80% and 1.25 px, which has a contrast of 1.37 with the land here. The border is a dark plum core over a cream outline, so that it reads on every ground, and a ribbon on the relief keeps its width at any slope (`GroundLineStyles`). The global map uses the coarse border level and a region the fine one, as the reference's zoom bands do.
- **State borders, roads and railways have their own colors.** The reference draws roads as white on black at 75% and railways as black on white, which pass for the grid and the territory borders on this map. Each kind has a light and a dark part and a width of its own, and every two kinds differ in color, dash or width (`GroundLineStylesTests`).
- **The gold ring pulses, and a selected piece lifts.** See [selection-model.md](selection-model.md), Known Deviations. A lift is a plain height above the resting place (`UnitPiece.Lift`) that the stalk follows, so the same height carries a flying piece.
- **The gold ring lies on the ground,** because a piece hovers above it. It lies over every line and under the airport, seaport and city marks, the names, the labels and the pieces, as the hex marks do, so a selected piece covers the ring's near side (`MapDrawOrder.SelectionRings`).
- **The selected hex's outline** follows the border on both sides of it and is wider than the reference's.
- **The scale** measures the ground at the middle of the view, because the map is tilted.
- **Names are labels of the engine, not canvas text.** Each name is a billboarded label of fixed screen size with the engine's outline as its halo, drawn at twice its size for sharpness, so its edges differ slightly from the browser's text. The font, spacing and placement rules are the reference's, with the differences below.
- **Names have darker ink, and light names on the sea.** The reference's `3B3F46` and its sea blue `2A5676` with a 0.55 halo read at about 2.6 to 1 beside other names on this map, and its dark sea names vanish on the dark sea. Land names are `1B1E23` and sea names `C9E1F0` on a `0F1A26` halo, the halos are 0.85 and 0.9 opaque, a name beside other names keeps 0.95 of its opacity, and state, large sea and small water names are 12, 11 and 10 px (`PlaceNameColors`, `PlaceNameRules`). At the owner's request (December 24, 2026) every name is drawn heavier than its face (`NameFonts`, about one weight step), with a thinner halo: 1.5 px for continents and 1 px for every other name.
- **A place name moves off a city name, off the hex codes and status icons, and off the build panels.** The reference lets them overlap. Here the place name moves by the reference's own steps, or is left out when no place is free. The panels' boxes are sent when their positions, rounded to 4 px, change, at most once in six frames while the camera moves.
- **Names lie over the city disks and the airport and seaport marks.** A mark over a name makes it unreadable. Only the hex codes, labels and icons, which names keep clear of, and unit pieces cover names.
- **Names are placed off the main thread and appear a few frames late.** A name shows when the worker is done, at most once in six frames while the camera moves.

### Labels and the T Key

- **Small hexes show no code or icon.** A hex under 30 px across shows none, nor a panel that offers nothing, where the reference draws its text at every zoom and lets it pile up. A code needs 48 px, as the reference's size rule says.
- **T hides the fill by painting every hex's land in the unexplored land color.** The sea is drawn from the elevation data and stays, so land and sea can still be told apart, which the reference's basemap also allows.
- **Other seats' queues show a question mark.** The reference shows the turns of every seat when fog is off, but a seat's view never holds another seat's queue.
- **Labels draw through hills.** They have no depth test, like the pieces, so a label behind a ridge still shows.

### What the Data Does Not Hold

- A view says how many cells of a hex were lost and not which, so rubble takes the first cells of its kind in cell order.
- A live view does not say which units of another side are hired, so an observer of a live match sees no `¤` on them. The reference shows it for every side, and so does a replay.
- **A bar while the lines and names load.** The reference draws its lines and names from data it already holds. Here a flowing 240 by 10 px bar shows at the top center of the map area, below the top bar, while the first read of the packs runs for more than 2 seconds ([notifications-and-feedback.md](notifications-and-feedback.md), Machine Work).

## Open Questions

None.

## Code Entry Points

- `AgentWars.Presentation/Map`: `MapPalette`, `MapPalettes` and `MapPaletteChoice`: every color of the ground, sea, lines, hints, names, haze and hex grid in one record, the palette in force, a pick held back while a map loads, and the event that recolors every map on screen. `TerrainPalette`, `TerrainMaterials`, `MapHaze`, `GroundLineStyles`, `HintKinds`, `SeaLook` and `PlaceNameColors` read the palette in force.
- `AgentWars.Godot/Play`: `MatchMap` and `MapInput`.
- `AgentWars.Godot/Terrain`: `CameraRig` with `CameraGlider`, `StreetLayer` with `street_grid.gdshader`, `TerrainView` with `terrain.gdshader` (which draws the coastline) and the shared `hex_marks.gdshaderinc`, `sea_look.gdshaderinc`, `ground_materials.gdshaderinc` and `haze.gdshaderinc`, `HintLayer` with `HintMeshes`, `hint.gdshader` and `hint_lined.gdshader`, `LookBands`, `LookSwitches`, `MapLighting`, `CellLookLayer`, `UnitLayer`, `UnitPiece` with `PieceTabs`, `PieceCracks` and `UnitPieceKit`, `WallLayer`, `InfraLayer` and `InspectionLayer`, and `MapDetails` with `GroundLineLayer` (`ground_line.gdshader`) and `PlaceNameLayer` for the lines and names. The weather is `MapWeather` with `WeatherUniforms` and `weather_look.gdshaderinc`, `ModelPaint` with `model_weather.gdshaderinc`, `CloudDecks` (`cloud_deck.gdshader`), `WeatherParticles` (`rain.gdshader`, `snow.gdshader`) and `HeatShimmer` (`heat_shimmer.gdshader`).
- `AgentWars.Presentation` for the weather: `ShownWeather` in `Board`, `WeatherLook`, `WeatherZoom`, `WeatherCellTable`, `ProofWeather` and `ProofWeatherField` in `Map`, and `WeatherGrid`, `WeatherGridImage`, `ChamferSweep`, `ParticleField` and `HintFootprint` in `Surface`.
- `AgentWars.Presentation`: `MapBoard`, `MapFraming`, `UrbanSpots`, `UrbanSlots`, `CityTurn`, `UrbanFootprint`, `StreetGrid`, `StreetSizes`, `UrbanHeights`, `FortificationWalls`, `WallDimensions`, `WallMesh`, `WallSurfaces`, `UrbanBlockChanges`, `InfraMarks`, `InfraGlyphs`, `InspectionLayers`, `HexOverlays`, `BuildPanels` and `PanelGeometry` in `Build`, `HexIconLines`, `ProductionLabels`, `PieceLooks`, `CrackLevels` and `PileDamage` in `Board`, `TerrainPalette`, `TerrainMaterials`, `MapHaze`, `MapLookBands`, `MapZoom`, `MapDetailLevel`, `MapDrawOrder` and `GroundLineStyles` in `Map`, `DetailView`, `CloseViewGate`, `CameraPose`, `PieceGeometry`, `PieceMesh`, `CrackPatterns`, `CrackMesh`, `CrackColors`, `PiecePick`, `SeaRipples`, `SeaLook`, `ShoreDistanceGrid`, `HintKinds`, `HintLevels`, `TerrainLevels`, `ForestTrees`, `DeciduousTreeMesh`, `HintPlacement`, `HintMeshData`, `HintEdges`, `GroundDetail`, `TileableNoise` and `CameraGlide` in `Surface`, the line tiles in `Lines` and the names in `Names`.
