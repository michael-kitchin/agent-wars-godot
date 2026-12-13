# Minimap

A small top-down picture of the whole map, with the outline of what the camera shows.

## Purpose

Let the player see where the camera is on the whole map, and turn the map modes and the legend on and off once their tabs exist.

## Availability

Shown in a match, at the map's top left, 12 px in from the edges, as in the reference. Hidden in the lobby and while loading.

## Information Displayed

- An overview of the whole map from straight above, 280 by 200 px: the terrain in the colors of the main map, with simple shading from the heights, and the neutral land of the main map on a hex that this seat has not explored. It shows no territory, fog or units, as in the reference, and does not follow the relief setting beyond the heights' shading.
- The outline of the camera's footprint, 2 px wide in `#5a7090`. Where it crosses the edge of the global map, it is cut and drawn in both parts. It is hidden while the camera shows the whole map.
- A collapse button on the overview's upper-left corner, 32 px square, with a chevron that points up while the minimap shows and down while it is collapsed.
- A button on the overview's lower-left corner, the same size, that shows or hides a row of five tabs under the overview: Weather, Tech, Control, Production and Legend. Each tab is 56 by 58 px, with an 18 px icon above a 9 px label. The row is hidden at first.

## Inputs and Responses

- Click, drag and wheel on the overview do nothing. The minimap only shows the camera.
- The collapse button slides the panel into its corner over 150 ms, until only the button is left, and back.
- The tabs button shows and hides the tabs. Hiding them also closes the legend.

## States

Open and collapsed. The state lasts until the client closes.

## Invariants

- The minimap shows the whole map, even when the main map is zoomed in.
- It draws nothing that a seat may not know, because it draws no seat's units, territory or fog.
- The overview takes no input. Only the buttons and the tabs do.

## Strategic and Tactical Differences

Strategic only.

## Several Humans

None. The picture is the same for every seat.

## Related Documents

- [map-surface.md](map-surface.md)
- [../ui-style-guide.md](../ui-style-guide.md)
- [../architecture-v1.md](../architecture-v1.md), Map Rendering

## Known Deviations

- The overview is a neutral base map, as the reference's is: pale land with relief, and a darker blue sea than the reference's (the user asked for darker water so that land and sea differ at a glance). It paints once and shows no terrain class, so it never reveals terrain that the seat has not explored. The reference's hillshade differs from it only in look.
- The five tabs, their button and the terrain legend come with the console and panels work (G4.2).
- The overview shows the terrain colors of the 3D map instead of the reference's hillshade, so that both maps read alike.
- The outline is the footprint of a tilted camera that turns, so it is not a rectangle as in the reference.

## Open Questions

None.

## Code Entry Points

`MinimapPanel` in `AgentWars.Godot/Chrome`, `MinimapPainter` in `AgentWars.Presentation/Board`.
