# Strategic Map Hovering Pieces and Build Panels: Visual Spec

## Purpose

This document describes a new look for two things on the strategic map of the Godot client:

- **Unit tokens.** The flat coins that face the camera become solid, lit game pieces that hover level above the terrain on a thin stalk.
- **Build buttons and production labels.** The bright chips and the flat zoomed-out labels become small signboards ("build panels") that stand on the terrain.

It also replaces the six unit symbols with a simpler set.

This is a visual spec. It says what the player should see. It does not say which scenes, nodes, or classes to change. A code-level spec will be written from this one.

## How To Read This Document

Read the whole document before changing anything. Then open every image listed under Supporting Media and keep them open while you work. When the text and an image seem to disagree, the text wins, and you should say so in your summary.

Three rules apply everywhere:

- **Only the look changes.** Every rule about when a token, a build button, or a production label appears, what text it shows, and what a click or hover on it does stays exactly as it is today. There are two deliberate exceptions, both for build panels: where a panel sits in its hex (see Placement), and the removal of the separate zoomed-out drawing (see Zoom Behavior).
- **Do not invent states.** If the current tokens show something this document does not mention, keep showing it, use the closest rule in the States table, and list it in your summary.
- **Sizes are relative.** Sizes are given as multiples of `R`, the piece radius, so they work on any map. See Units Of Measure.

## Supporting Media

All paths are relative to this file. The media folder is `2026-12-26-strategic-map-hovering-pieces-media/`.

| File | What It Shows |
|---|---|
| `before-near.png`, `before-far.png` | The Godot build today, at two zoom levels. This is the look being replaced. |
| `target-near.png` | The target look, zoomed in. Start here. |
| `target-far.png` | The target look, zoomed out to a typical playing distance. |
| `target-rotated.png` | The target look with the camera rotated. Symbols stay upright and tabs keep their places. |
| `target-whole-map.png` | The target look with the whole map in view. Pieces and panels simply get smaller. |
| `closeup-single.png` | One unit: a single layer, no count tab. |
| `closeup-stack.png` | A stack of 4 with its count tab, stalk, ground shadow, and a build panel. |
| `closeup-tall-stack.png` | A stack of 22: it is 20 layers tall and the tab reads 22. |
| `closeup-marker.png` | A stack of 10 with a count tab at the upper right and a marker tab at the bottom center. |
| `closeup-missile.png` | The new missile symbol on a piece, with clickable and non-clickable panels nearby. |
| `piece-and-panel-anatomy.png` | Dimensioned drawings of a piece and a build panel. |
| `unit-symbols-sheet.png` | Each current symbol beside its replacement. |
| `symbols/*.svg` | The six replacement symbol files. |
| `reference/three-js-study-main.js` | The source of the mockup that produced the target images. |

The target images come from a mockup, not from the game. Its terrain, hex borders, lighting, and text font are approximations. Copy the pieces and panels from it, and leave the game's terrain, borders, and fonts as they are.

The mockup source is three.js, not Godot. Use it as a reference for shapes and numbers only, and do not port its structure. The functions that matter are `buildHover`, `addCount`, `addMarker`, `countTopTexture`, `pieceTopTexture`, `buildButton`, and `plateTexture`. The file also contains earlier looks that were rejected: `buildPin`, `buildPiece`, `buildBlock`, and everything to do with flags. Ignore those.

## Terms

- **Piece:** the new unit token. One piece stands for the same group of units that one token stands for today.
- **Layer:** one disc in a piece. A piece is a stack of layers.
- **Top face:** the flat upper surface of the top layer. It carries the unit symbol.
- **Count tab:** the small disc at the upper right of a stack that shows the number of units.
- **Marker tab:** a small disc at the bottom center of a stack that shows a marker, such as the mercenary sign.
- **Tab:** a count tab or a marker tab.
- **Stalk:** the thin rod from the terrain up to the underside of the piece.
- **Ground shadow:** the soft dark disc on the terrain under a piece.
- **Build panel:** the signboard that replaces a build button, a hire button, or a production label.
- **Side color:** the map color of a seat, such as teal `#115E59` for seat 1 and rose `#9D174D` for seat 2. Use the colors the build already has for each seat.
- **Cream:** `#EFE6CF`. It replaces pure white on pieces and panels.
- **Viewer's right, upper right, near, and far:** directions as the player sees them on screen. "Near" is the side of a piece closest to the camera, which is the bottom of the piece on screen. "Far" is the side farthest from the camera, which is the top of the piece on screen.

## Units Of Measure

`E` is the edge length of a strategic hex in world units. Hexes on one map differ slightly in size. Use the average edge length for the map being shown, so every piece on that map is the same size.

`R` is the piece radius. `R = 0.40 × E`. A piece is therefore a little under half as wide as a hex.

Every other size is a multiple of `R`. The Dimension Reference table at the end lists them all.

## What Changes At A Glance

| Element | Today | Target |
|---|---|---|
| Unit token | Flat coin that always faces the camera, white ring, white symbol | Solid lit disc that lies level, cream ring, cream symbol on its top face |
| Stack | Two or three offset coins | One layer per unit, stacked vertically, up to 20 layers |
| Unit count | White number floating beside the coin | Number on a small lit tab attached to the upper right of the stack |
| Markers such as the mercenary sign | A character drawn flat on the coin | The same character on a small lit tab attached to the bottom center of the stack |
| Height above terrain | Coin on a long leaning stalk | Piece hovering `1.6 R` above the terrain on a short vertical stalk |
| Anchor on the terrain | Dot at the foot of the stalk | Small ball at the foot of the stalk plus a soft ground shadow |
| Unit symbols | Detailed symbols | Simpler symbols from `symbols/` |
| Build and hire buttons | Bright chips that face the camera | Signboards on two posts, leaning back toward the camera |
| Zoomed-out production labels | Flat text with no background | Removed. The same signboards are used at every zoom level. |
| Flags | None | None. Do not add flags or banners. |

## Unit Pieces

See `closeup-stack.png` and the Piece Anatomy drawing in `piece-and-panel-anatomy.png`.

### Shape And Size

A piece is a stack of identical round layers, like a stack of checkers or poker chips.

- Each layer is a flat cylinder of radius `R` and thickness `0.19 R`.
- The top edge of each layer has a small chamfer, about `0.04 R`.
- Each layer has a shallow groove near its bottom edge, so that two layers in a stack read as two separate discs. Any treatment that makes the layers easy to tell apart is acceptable, such as a groove, a chamfer, or a thin dark line.
- The layers sit directly on top of each other with no gap and no offset.

The piece is always level. Its top face is horizontal, parallel to sea level. It never tilts to follow a slope and it never tilts toward the camera.

Only the look of separate layers is required. A stack does not have to be built from one object per layer.

### Stack Height

The number of layers equals the number of units the piece stands for, up to a limit of 20.

- 1 unit: 1 layer.
- 4 units: 4 layers.
- 20 units: 20 layers.
- 22 units: 20 layers. The count tab still reads 22.

Put the limit of 20 in one named constant so it is easy to change.

See `closeup-single.png`, `closeup-stack.png`, and `closeup-tall-stack.png`.

### Hovering, Stalk, And Ground Shadow

The piece hovers above the terrain. It does not rest on it.

- **Lift:** the underside of the bottom layer is `1.6 R` above the terrain height at the center of the hex. The lift is the same for every piece, whatever its stack height. A taller stack grows upward from there.
- **Stalk:** a thin vertical cylinder of radius `0.05 R`, from the terrain at the hex center up to the center of the piece's underside. Its length is therefore the lift, `1.6 R`. It is the same color as the body of the piece. It is vertical, not leaning.
- **Foot:** a small ball of radius `0.13 R` at the bottom of the stalk, centered on the terrain surface, in the same color as the stalk.
- **Ground shadow:** a soft, round, dark patch on the terrain, centered on the foot. Its diameter is `2.7 R`. It is darkest at the center, about 55% black, and fades smoothly to fully transparent at its edge. It lies on the terrain and follows the slope.

On a water hex, "terrain" means the water surface.

The ground shadow is always directly under the piece. It is not cast by the sun and it does not move with the light. Its job is to show which hex the piece belongs to, because at the game's camera angle the piece often hides its own stalk.

If the engine's sun also casts a real shadow from the piece onto the terrain, turn that off for layers, tabs, stalks, and feet. Two shadows in different places make it unclear where the piece stands. Layers and tabs may still shade each other.

### Top Face

The top face of the top layer shows what the unit is. See the Top View in `piece-and-panel-anatomy.png`.

- The face is filled with the same color as the body of the piece.
- A cream ring runs around it. The ring's center line is `0.84 R` from the center and the ring is `0.06 R` wide.
- The unit symbol is drawn in cream, centered on the face. Fit the whole symbol file, including the margin built into it, into a square `1.45 R` on a side.
- The face is lit by the scene, like the rest of the piece. It is not an unlit overlay.

Only the top layer has a symbol and a ring. The other layers are plain.

### Count Tab

The count tab shows the number of units in the piece. It replaces the floating number. See `closeup-stack.png`.

- A piece that stands for exactly 1 unit has no count tab.
- A piece that stands for 2 or more units has one.
- The tab is a small flat cylinder of radius `0.45 R`, with the same thickness as a layer, `0.19 R`. It is level, like the layers.
- **Horizontal position:** the center of the tab is exactly on the rim of the stack, so the rim cuts the tab in half when seen from above. It sits at the viewer's upper right: 45 degrees around the rim from the viewer's right toward the far side.
- **Vertical position:** the top surface of the stack passes through the middle of the tab's thickness. Half of the tab is above the top of the stack and half is below it.
- The tab is the same color and the same material as the layers, and it is lit the same way.
- Its top face has a thin cream ring near its edge and the count in bold cream digits, centered. Use the build's existing bold UI font. A one-digit number is about half the tab's diameter tall. Shrink two-digit numbers so they fit inside the ring.
- The number is the true count, even when it is above the 20-layer limit.

The tab will overlap the cream ring of the top face and may cover a corner of a wide symbol. That is expected and accepted.

### Marker Tabs

Some tokens carry a small marker today. The known one is the mercenary sign, a currency character drawn on a token that still contains a mercenary. Any marker of that kind is now drawn on a marker tab. See `closeup-marker.png`.

A marker tab is made exactly like a count tab. Only its position and its content differ.

- **Size, thickness, material, color, ring, and lighting:** the same as the count tab.
- **Content:** the same character the marker uses today, in bold cream, centered, sized like a one-digit count.
- **Horizontal position:** centered left to right on the piece as the viewer sees it. The center of the tab is exactly on the rim of the stack at its nearest point to the camera, so the rim cuts the tab in half when seen from above.
- **Vertical position:** the same as the count tab. The top surface of the stack passes through the middle of the tab's thickness, so half of the tab is above the top of the stack.
- **When it is shown:** under exactly the conditions the marker is shown today.

A piece can have both a count tab and a marker tab. They do not touch.

The marker tab will cover the lower edge of the symbol, as the count tab covers its upper right. That is expected and accepted.

If the build has more than one kind of marker and two could apply to the same piece, put the first at the bottom center, and put each further one beside it along the near rim, alternating left and right, far enough apart that the tabs do not overlap. List every marker you find in your summary.

### Facing The Camera

The player can rotate the camera. The piece must stay readable from every direction.

- The whole piece, including its tabs, turns about its own vertical axis so that the symbol is always upright for the viewer.
- Because the tabs turn with the piece, the count tab is always at the viewer's upper right and the marker tab is always at the bottom center.
- The piece turns only about the vertical axis. It never pitches or rolls.

See `target-rotated.png`. Compare it with `target-near.png`: the terrain has turned, and the symbols and tabs have not.

### Colors And Material

- **Body, stalk, foot, and tabs:** the owner's side color.
- **Rings, symbol, count digits, and marker characters:** cream `#EFE6CF`.
- **Material:** a matte, slightly satin painted surface. In the mockup this is roughness about 0.5 and metalness under 0.1. It should not look glossy, metallic, or glassy.
- **No outline.** The white ring around the outside of today's coin is removed. Do not draw an outline around the piece.

Once lit, the top face should read as the same hue as the side color today. If the lit result looks washed out or too dark, adjust the material or the light, not the hue.

### Lighting

The pieces must look like solid objects. That is the point of this change.

- The top faces must be clearly lit, so the symbol is easy to read.
- The sides of the layers must be visibly darker than the top face, so the stack reads as three-dimensional.
- Do not use an unlit or flat-shaded material for the body. A flat, evenly colored piece is the look being replaced.

Use the scene's existing sun and ambient light. If the top faces are too dark with the existing light, say so in your summary instead of adding a new light.

### Overlap And Depth

Pieces, tabs, stalks, and build panels are ordinary solid objects in the scene.

- They hide what is behind them and are hidden by what is in front of them, including terrain. A mountain between the camera and a piece hides the piece.
- A piece nearer the camera may cover part of a piece or panel farther away. That is accepted.
- Do not force pieces or panels to draw on top of everything.
- The ground shadow is drawn on the terrain surface, under every piece and panel.

### States The Current Tokens Already Show

Today's tokens show more than a symbol and a color. Keep every one of these. The conditions that trigger each state do not change. Only the way it is drawn changes.

| State Today | How To Draw It On A Piece |
|---|---|
| Owned by a seat | Body, stalk, foot, and tabs in that seat's side color. Rings, symbol, digits, and marker characters in cream. |
| Neutral units | Body, stalk, foot, and tabs in the neutral token color the build uses today (near-black). Rings, symbol, digits, and marker characters in the neutral ring color the build uses today (light gray), not cream. |
| A hex with units of more than one owner, shown today as a gray token with a dark symbol | One piece with a gray body, stalk, foot, and tabs, and dark rings, symbol, digits, and marker characters, using the same gray and dark colors as today. Layers and the count tab use the total number of units shown. |
| A piece that holds more than one unit type | The mixed symbol, as today. |
| Selected | Every ring on the piece is drawn in the build's selection gold instead of cream: the ring on the top face and the ring on each tab. Nothing else changes color. |
| Mercenary marker, and any other marker drawn on a token | A marker tab. See Marker Tabs. |
| Last-known enemy position, if the build draws it differently from a unit in view | Apply the same distinguishing treatment to the whole piece: layers, tabs, stalk, and foot. |
| Symbol mirrored for seats other than the player's, if the build does this | Keep mirroring, applied to the new symbols. |
| A unit moving during playback | The whole piece moves together: layers, tabs, stalk, foot, and ground shadow. The foot and shadow follow the terrain height along the way. |

### Clicking And Hovering On A Piece

Nothing about interaction changes. Whatever a click, double-click, or hover on a token does today, the same action on a piece does the same thing. The clickable area is the visible piece: its layers and its tabs.

### Other Overlays Near A Token

Some overlays are placed relative to a token or its hex today, such as order lines, range outlines, combat marks, dice chips, battle-entry markers, and the stack callout. Do not move or restyle them as part of this work. If one of them now collides with a piece or a build panel, or points at the wrong height, list it in your summary.

### Scaling With Zoom

Pieces are objects in the world. They have a fixed world size and get smaller on screen as the camera zooms out, like the terrain does.

- Do not keep pieces, tabs, or symbols at a constant screen size.
- Do not switch to a different, flatter drawing when zoomed out.

See `target-whole-map.png` for how small they get. That is acceptable.

### What Is Removed

- The flat coin that faces the camera.
- The white outer ring.
- The offset second and third coins that show a stack.
- The floating count number beside the coin.
- The marker character drawn flat on the coin.
- The long leaning stalk and its dot.

## Unit Symbols

See `unit-symbols-sheet.png`. The left column is today's symbol and the right columns are the replacement.

### Files

The media folder has six replacement files under `symbols/`:

| Unit Type | File | Description |
|---|---|---|
| Infantry | `infantry.svg` | A helmeted figure seen from the front, holding a rifle across the body |
| Armor | `armor.svg` | A tank in side view, gun pointing right |
| Naval | `naval.svg` | A warship in side view, bow to the right |
| Air | `air.svg` | An aircraft seen from above, pointing to the upper right |
| Missile | `missile.svg` | A rocket pointing straight up, with two tail fins and a small exhaust flame below it |
| Mixed | `mixed.svg` | An eight-point burst made of four crossed bars |

Each file:

- Is named after its unit type, the way the reference game names its symbol files.
- Uses `viewBox="-2 -2 52 52"`. The drawing occupies the 48-unit square from 0 to 48, and a 2-unit margin surrounds it.
- Is filled pure white, `#ffffff`, so it can be tinted to any color.
- Ends with a `<metadata>` block of content-provenance data. It does not affect how the symbol is drawn. Leave it in place.

### How To Switch

1. Find where the build keeps its unit symbol files. There should be one for each of the six unit types in the table above.
2. Replace each one with the file for the same unit type from `symbols/`. Keep the name the build already uses for each file, so nothing that refers to it breaks.
3. If the build keeps imported or rasterized copies of the symbols, such as Godot `.import` data or a texture atlas, regenerate them so the new shapes are used.
4. Check that all six symbols are scaled the same way. In the reference game, the mixed symbol used a different viewBox from the other five. All six replacement files use the same viewBox. If any code scales one symbol specially to make up for a difference like that, remove the special case.
5. On map pieces, tint the symbol cream `#EFE6CF` instead of white.
6. Search for every other place a unit symbol is drawn and confirm the new shape appears there too. See the next section.

Do not edit the shapes in the SVG files. If one does not import cleanly, say so in your summary.

### Other Places Symbols Appear

The unit symbols are also used outside the map, in places such as the selection panel, the build popup, reports, dice chips, and the new-game screen. Those places get the new shapes automatically once the files are replaced.

Leave their colors alone. The cream tint applies only to map pieces. If a symbol looks wrong in one of those places, for example clipped or off-center, list it in your summary and do not restyle that place.

## Build Panels

See `closeup-stack.png`, `closeup-missile.png`, and the Build Panel Anatomy drawing in `piece-and-panel-anatomy.png`.

### What A Build Panel Replaces

A build panel replaces all three of these:

- The build button on a hex where the player can build.
- The hire button on a hex where the player can only hire.
- The production label on a hex, including the plain, flat label shown when zoomed out and the labels shown on other hexes while production display is on.

Each of those becomes one build panel on that hex. A hex never has more than one.

### Shape And Size

A build panel is a small signboard standing on the terrain.

- **Board:** a thin rectangular slab, `2.16 R` wide and `0.64 R` tall, about `0.06 R` thick, with slightly rounded corners.
- **Lean:** the board leans back 28 degrees from vertical, so its face tilts up toward the camera. Its top edge is farther from the camera than its bottom edge.
- **Clearance:** the bottom edge of the board is `0.48 R` above the terrain.
- **Posts:** two thin vertical posts of radius `0.04 R` hold it up. They run from just below the terrain surface up into the back of the board. They are placed near the ends of the board, about one seventh of its width in from each end. They are dark gray, `#2B2F33`.
- **Shadow:** the board and posts may cast a normal sun shadow onto the terrain. This helps them look planted. They do not get a soft ground shadow like the pieces.

The posts must be long enough to reach the terrain on a slope. Start them below the surface so no gap shows.

### Placement

- The panel stands inside its hex, between the hex center and the camera. Its center is `1.5 R` from the hex center, measured along the ground toward the camera.
- Its height follows the terrain at that point. On a water hex, that is the water surface.
- The board always faces the camera. When the camera rotates, the panel turns about its vertical axis, and it also moves around the hex center so that it stays on the side nearest the camera.
- This puts the panel in front of and below the hovering piece on screen, so the two do not cover each other. See `closeup-stack.png`.

The position is the same whether or not the hex holds units or infrastructure. The current rule that moves a label to a lower band in some cases is no longer needed for build panels.

### Fill Color

The fill of the board's face shows whether a click will do anything.

- **Clickable:** if clicking it opens the build popup or the hire popup for the player, the face is filled with the player's own side color.
- **Not clickable:** every other panel is filled black, `#141414`. This includes a production label on a hex the player cannot build or hire on, and labels on other sides' hexes.

Both kinds have a thin, darker border around the face, `#0B0F12`, about 4% of the board's height wide.

The fill follows whether the hex offers the player a build or hire popup. It does not flicker to black during the short periods when clicks are ignored, such as during playback.

See `closeup-missile.png`. It shows teal clickable panels and black non-clickable panels side by side.

### Icon And Text

The content of the face does not change. It is the same production icon and the same text the button or label shows today, such as `66 / ∞t` or `150`.

- **Production icon:** the crossed-hammers icon at the left of the face, a little under half the board's height tall. Keep coloring it exactly as the build colors it today, in every case. Do not change that logic. The mockup images show it in gold only as an example.
- **Text:** to the right of the icon, left-aligned and vertically centered, in cream `#EFE6CF`, in the build's existing bold UI font. Capital letters and digits are about 40% of the board's height tall.
- The face is lit by the scene, like the pieces.

If the text for some hex is too long for the board, shrink the text to fit. Do not widen the board.

### Zoom Behavior

- Build panels are objects in the world, like pieces. They have a fixed world size and get smaller on screen as the camera zooms out.
- The flat, zoomed-out versions of the production labels and build buttons are removed. There is no separate zoomed-out drawing.
- Wherever a build button, hire button, or production label is shown today, at any zoom level, a build panel is shown instead.
- A clickable panel is clickable, and filled with the side color, at every zoom level at which it is shown. The zoom level at which build and hire buttons used to give way to plain labels no longer applies.
- Wherever buttons and labels are all hidden today, for example in battle-detail zoom, during a tactical battle, or under the new-game screen, build panels are hidden too.

### Interaction

Apart from the zoom change above, nothing about interaction changes.

- A click on a clickable panel does what a click on the build or hire button does today, including Shift-click.
- The clickable area is the face of the board.
- A click on a black panel does what a click on a production label does today, which is normally nothing special.
- Tooltips and hover behavior stay as they are.

## What Must Not Change

- Which hexes show a token, a marker, a build button, a hire button, or a production label, and when, apart from the zoom change described under Zoom Behavior.
- The text of any label.
- The color logic for the production icon.
- What clicking, Shift-clicking, or hovering does.
- Selection, the stack callout, tooltips, order lines, and playback.
- Terrain, hex borders, infrastructure icons, weather and tech icons, and place names.
- The tactical battle view. This document covers the strategic map only.
- Symbols' colors in panels and dialogs outside the map.

## Acceptance Checks

Check each of these in the running game. Compare with the named image.

1. A single unit is one layer with no count tab. (`closeup-single.png`)
2. A stack of 4 is four layers with a tab that reads 4. (`closeup-stack.png`)
3. A stack of more than 20 is exactly 20 layers tall and its tab shows the true count. (`closeup-tall-stack.png`)
4. Every piece hovers at the same lift, on a vertical stalk, with a foot ball and a soft round shadow directly beneath it on the terrain.
5. Seen from above, the rim of the stack passes through the center of the count tab, and the tab is at the viewer's upper right.
6. Seen from the side, half of the count tab's thickness is above the top of the stack.
7. A piece that contains a mercenary has a marker tab at the bottom center, with the rim of the stack passing through its center and half of its thickness above the top of the stack. (`closeup-marker.png`)
8. Tabs are lit and shaded like the layers. They are not flat overlays.
9. After rotating the camera a quarter turn, every symbol is still upright, every count tab is still at the upper right, and every marker tab is still at the bottom center. (`target-rotated.png`)
10. The top face is brighter than the sides of the layers.
11. All six unit types show the new symbols, on the map and elsewhere. (`unit-symbols-sheet.png`)
12. A selected piece shows a gold ring on its top face and on each of its tabs.
13. Neutral pieces and mixed-owner pieces use their existing special colors.
14. A piece behind a mountain is hidden by the mountain.
15. Build panels stand on two posts, lean back toward the camera, and sit between the hex center and the camera. (`closeup-stack.png`)
16. A panel that opens the build or hire popup is filled with the player's side color. Every other panel is black. (`closeup-missile.png`)
17. The production icon is colored exactly as it is today.
18. Zooming all the way out shows the same pieces and panels, only smaller. No flat labels appear at any zoom. (`target-whole-map.png`)
19. Clicking a clickable panel opens the same popup as before, at every zoom level at which the panel is shown.
20. Clicking a piece does what clicking its token did before.
21. No flags or banners appear anywhere.

## Assumptions To Confirm

These choices were made while writing this document and were not all discussed. Confirm or change them when writing the code-level spec.

- **Marker tabs sit at the bottom center, on the near rim.** The request was for markers "raised in the center of the unit stack" and bisected vertically like the count tab. This document reads "center" as centered left to right, with the tab on the near rim so it does not hide the middle of the symbol. If the middle of the top face was meant, only the Horizontal Position line under Marker Tabs changes.
- **Clickable panels stay clickable when zoomed out.** Removing the flat zoomed-out labels means panels are shown at every zoom. This document makes them clickable wherever they are shown.
- **Hire-only buttons lose their own color.** Today a hire-only button has a light fill that sets it apart from a build button. Under the rule in this document it is filled with the side color like any other clickable panel. If the production icon on a hire-only button is dark today, it may be hard to see on the side color.
- **Panels may crowd infrastructure icons.** A panel sits in the camera-side half of the hex. If airport or seaport icons are drawn there, they may overlap, and one of them will need to move.
- **Selection is shown only by gold rings.** If that proves too subtle on a tall stack, a gold rim on the top layer is the next thing to try.
- **Sizes were tuned at one camera angle.** The mockup camera looks down at about 52 degrees from horizontal with a narrow field of view. If the game's camera is much flatter or steeper, the lift and the panel lean may need adjusting.
- **No minimum on-screen size.** When zoomed far out, count digits become small. If that is a problem in play, a minimum size for the tabs is the first thing to add.
- **The special states, the marker, and the symbol file details** were taken from the reference game's code and documentation, not from the Godot build, which was not available when this was written. Check each against what the build really draws.

## Dimension Reference

`R = 0.40 × E`, where `E` is the average edge length of a strategic hex on the map being shown.

| Part | Dimension | Value |
|---|---|---|
| Layer | Radius | `R` |
| Layer | Thickness | `0.19 R` |
| Layer | Top edge chamfer | `0.04 R` |
| Stack | Maximum layers | 20 |
| Piece | Lift, terrain to underside | `1.6 R` |
| Stalk | Radius | `0.05 R` |
| Stalk | Length | `1.6 R`, the same as the lift |
| Foot ball | Radius | `0.13 R` |
| Ground shadow | Diameter | `2.7 R` |
| Ground shadow | Darkness at center | About 55% black, fading to 0% at the edge |
| Top face ring | Center line radius | `0.84 R` |
| Top face ring | Width | `0.06 R` |
| Symbol | Square the whole file is fitted into | `1.45 R` on a side |
| Count tab and marker tab | Radius | `0.45 R` |
| Count tab and marker tab | Thickness | `0.19 R` |
| Count tab and marker tab | Center, vertically | Level with the top of the stack |
| Count tab | Center, horizontally | On the stack's rim, at the viewer's upper right, 45 degrees from the viewer's right toward the far side |
| Marker tab | Center, horizontally | On the stack's rim at its nearest point to the camera |
| Build panel board | Width | `2.16 R` |
| Build panel board | Height | `0.64 R` |
| Build panel board | Thickness | `0.06 R` |
| Build panel board | Lean back from vertical | 28 degrees |
| Build panel board | Bottom edge above terrain | `0.48 R` |
| Build panel posts | Radius | `0.04 R` |
| Build panel posts | Position | About one seventh of the board's width in from each end |
| Build panel | Distance from hex center toward the camera | `1.5 R` |
| Build panel border | Width | About 4% of board height |
| Build panel icon | Height | A little under half the board's height |
| Build panel text | Height of capitals and digits | About 40% of the board's height |

| Color | Value |
|---|---|
| Cream, for rings, symbols, digits, marker characters, and panel text | `#EFE6CF` |
| Non-clickable panel fill | `#141414` |
| Panel border | `#0B0F12` |
| Panel posts | `#2B2F33` |
| Side colors, neutral colors, mixed-owner colors, selection gold, production icon colors | Use the values the build already has |
