# Minimap

A small top-down picture of the whole map, with the outline of what the camera shows.

## Purpose

Let the player see where the camera is on the whole map and where the visible stacks and territory are, while the main map is tilted.

## Availability

Shown in a match, in the lower right corner, 12 px in from the edges. Hidden in the lobby and while loading.

## Information Displayed

- An overview of the whole map from straight above, in the colors of the main map: terrain, controller tint and fog, with simple shading from the heights. It is repainted when territory or fog changes, off the main thread, and does not follow the relief setting beyond the heights' shading.
- A dot for each visible stack, in its owner's map color. A dot with a mixed owner is gray.
- The outline of the camera's footprint. Where it crosses the edge of the global map, it is cut and drawn in both parts.
- A collapse button on the panel's corner. Collapsed, only that button remains, with its chevron turned.

## Inputs and Responses

- Click, drag and wheel on the overview do nothing. The minimap only shows the camera.
- The collapse button folds the panel and unfolds it.

## States

Open and collapsed. The state lasts until the client closes.

## Invariants

- The minimap shows the whole map, even when the main map is zoomed in.
- It draws only what this seat's view holds: fog and last-seen markers follow the board.
- It takes no input except its collapse button.

## Strategic and Tactical Differences

Strategic only.

## Several Humans

The overview, the dots and the fog are those of the viewed seat, or of every side while observing.

## Related Documents

- [map-surface.md](map-surface.md)
- [../ui-style-guide.md](../ui-style-guide.md)
- [../architecture-v1.md](../architecture-v1.md), Map Rendering

## Known Deviations

- The five map-mode tabs (Weather, Tech, Control, Production, Legend) and the terrain legend come with the console and panels work. The tabs toggle and the legend are not drawn until then.
- Click-to-recenter is off, as in the reference.

## Open Questions

None.

## Code Entry Points

Filled in when the code is built: `MinimapPanel` in `AgentWars.Godot/Chrome`, `MinimapPainter` in `AgentWars.Presentation/Board`.
