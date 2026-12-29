# Terrain Legend

A small key that names the map's colors.

## Purpose

Tell the player what each ground color and each overlay on the map means.

## Availability

Opens from the Legend tab of the minimap ([minimap.md](minimap.md)), in a match and in a replay. It cannot open while the row of tabs is hidden, and hiding the row closes it.

## Information Displayed

Eleven rows in this order, each a chip of 18 by 12 px with a 1 px pale edge and a 2 px radius, then a word in 11 px text, with a 6 px gap between them and 2 px between rows, on the console's panel color:

- Water, Coastal, Wetlands, Plains, Forest, Mountain, Desert and Arctic, each in the color that the map paints that kind with. The chips read the same palette as the map, so they cannot disagree with it. They show each class's mean color, and the map shows a pattern around it.
- Urban, in the urban fill.
- Rubble, the urban fill with a dark red crosshatch at 45 degrees, its lines 4 px apart and cut at the chip's edge (`LegendHatch`).
- Fortified, the urban fill with a level 4 fortification wall seen from above, its tops in seat 1's map color over a one-pixel sliver of the stone gray of its sides (`LegendWall`). It is taken from a hex smaller than the map's, so its walls are thick enough to read at this size.

The legend opens 6 px to the right of the minimap panel, level with the map's top inset. When it would come within 12 px of the map's right edge it opens at the left inset, 6 px under the layer popup.

## Inputs and Responses

The legend takes no input of its own. The Legend tab opens and closes it.

## States

Open and closed. The state lasts until the client closes, and it is not saved.

## Invariants

- The chips are the map's own colors.
- It shows no seat's territory, units or fog.

## Strategic and Tactical Differences

Strategic only.

## Several Humans

None. The legend is the same for every seat.

## Related Documents

- [minimap.md](minimap.md)
- [map-surface.md](map-surface.md)

## Known Deviations

- **Map themes are a setting.** The reference's legend also lists its map themes. Here the legend shows the chips of the palette in force, and the palette is chosen in Settings, on the Settings tab, Map palette, which applies at once ([settings.md](settings.md)). The legend has no list of themes, and the tab's tip does not mention it.
- **Fortified's wall.** The chip draws a wall seen from above, as the map stands walls, where the reference's chip and map draw ticks.
- **Fortified's color.** The chip draws its wall's tops in seat 1's map color, where the reference uses the human's.

## Open Questions

None.

## Code Entry Points

`LegendPanel` and `LegendChip` in `AgentWars.Godot/Chrome`, `TerrainLegend`, `LegendPlacement`, `LegendHatch` and `LegendWall` in `AgentWars.Presentation/Panels`.
