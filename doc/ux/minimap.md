# Minimap

A small top-down picture of the whole map, with the outline of what the camera shows.

## Purpose

Let the player see where the camera is on the whole map, and turn the map modes and the legend on and off.

## Availability

Shown in a match, at the map's top left, 12 px in from the edges, as in the reference. Hidden in the lobby and while loading.

## Information Displayed

- An overview of the whole map from straight above, 280 by 200 px: a neutral base map in the unexplored colors of the main map (gray land, blue sea) with simple shading from the heights. As in the reference, it shows no terrain class, territory, fog or units, so it tells nothing that the seat has not explored. It is painted once for each match.
- The outline of the camera's footprint, 2 px wide in `#5a7090`. Where it crosses the edge of the global map, it is cut and drawn in both parts. It is hidden while the camera shows the whole map.
- A collapse button in the panel's upper-left corner, 32 px square, with a chevron that points up while the minimap shows and down while it is collapsed. It is dark, in the panel's color with its 1 px border, lighter under the pointer, and rounded only where its corner is the panel's: the top left while open, all four when the panel is the button.
- A button in the panel's lower-left corner, the same size and look, rounded at the bottom left, that shows or hides a popup of five tabs 6 px below the panel: Weather, Tech, Control, Production and Legend. Each tab is 56 by 58 px, with an 18 px icon above a 9 px label, in the console rail's tab colors. A tab that is on reads lighter, with a 3 px teal line on its top edge. The popup has a panel's border and 6 px corners, the panel does not grow, and it is hidden at first. Weather, Tech and Production are off at first and Control is on.

## Inputs and Responses

- Click, drag and wheel on the overview do nothing. The minimap only shows the camera.
- The collapse button slides the panel into its corner over 150 ms, until only the button is left, and back.
- The tabs button shows and hides the tabs. Hiding them also closes the legend, and leaves the layers as they were. Its chevron points up while the row shows.
- Weather and Tech show each hex's weather or tech tier icon while the bonus is on. Production shows a production panel on every explored hex, as holding T does. Control shows the territory borders and the home outlines, and off hides them. Each is a flip of its own layer. What the icons and labels look like is in [map-surface.md](map-surface.md), Hex Codes, Production Labels and Status Icons.
- Legend opens and closes the terrain legend ([terrain-legend.md](terrain-legend.md)).
- Each tab has a tip of its own.

## States

Open and collapsed. The state lasts until the client closes. The row, the legend and the four layers last the same time, across matches and replays, and are never saved, as in the reference. Collapsing the panel hides the row and the legend, and opening it brings them back as they were.

## Invariants

- The minimap shows the whole map, even when the main map is zoomed in.
- It draws nothing that a seat may not know, because it draws no seat's units, territory or fog.
- The overview takes no input. Only the buttons and the tabs do.

## Strategic and Tactical Differences

Strategic only. During a battle the minimap keeps showing the world and the box of the area that the battle covers, and has no tactical form, as in the reference, which does not change it in a battle.

## Several Humans

None. The picture is the same for every seat.

## Related Documents

- [map-surface.md](map-surface.md)
- [../ui-style-guide.md](../ui-style-guide.md)
- [../architecture-v1.md](../architecture-v1.md), Map Rendering

## Known Deviations

- **Shape.** The owner's decision of December 26, 2026: 6 px corners on the panel, its popup and the legend, dark buttons, the layers in a popup of their own and 6 px gaps, where the reference joins the tabs to the panel and keeps 8 px.
- **Colors.** The sea is the main map's darker blue ([map-surface.md](map-surface.md), The User's Decisions).
- **Shading.** A simple shade from the slope replaces the reference's hillshade picture.
- **No coastline.** The reference draws its coarsest coastline at 1 px. The user decided that the minimap shows none of the main map's lines or names, and its gray land and dark sea already show where the coast is.
- **The outline's shape.** It is the footprint of a tilted camera that turns, so it is not a rectangle.
- **Legend tip.** The Legend tab's tip leaves out the reference's "and its map theme", because the port chooses its map palette in Settings and the legend has no theme list.
- **Control off.** It also hides the home outlines, which the reference draws with the control layer too, and keeps the map's ground colors, which are not territory tints here.

## Open Questions

None.

## Code Entry Points

`MinimapPanel`, `MinimapTabRow` and `LegendPanel` in `AgentWars.Godot/Chrome`, `MinimapTabs` in `AgentWars.Presentation/Panels`, `MinimapPainter` in `AgentWars.Presentation/Board`. The client keeps one `MinimapTabs` in `ClientSettings.MapModes`.
