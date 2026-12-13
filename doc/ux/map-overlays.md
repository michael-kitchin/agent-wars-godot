# Map Overlays

What the map draws about orders and resolution, without opening a panel.

## Purpose

Show the consequence of the selection, the drafts and the standing orders, and of a resolved turn, on the map itself.

## Availability

Drawn in Strategic planning, Waiting and Playback whenever their condition is true. Nothing here takes a click. The lobby and the loading screen draw none of it.

## Information Displayed

| Overlay | Condition | Look |
|---|---|---|
| Reach outline | A ranged, strike or air-drop aim is on and the selection has a reach | The outline of the hexes in reach, in attack crimson `#B91C1C`, with moving dashes. Launch aiming draws none |
| Hover route | Units are selected, no aim is on, and the pointer is over a hex | The route that a double-click would order. Solid for the part covered this turn, dashed beyond. An air route is solid all the way |
| March | A standing order of this seat | This seat's map color. Solid to where this turn ends, dashed beyond (`StandingOrder.TurnEnds`) |
| Ferry | A ferry draft | This seat's map color, joining the airports of the stored path. The arrowhead is on the last segment only |
| Ranged attack | A draft | Crimson, solid, with an arrowhead |
| Air strike | A draft | Crimson, dashed, with an arrowhead |
| Missile launch | A draft | Crimson, dotted, with an arrowhead |
| Air drop | A draft | Drawn as an air strike. The infantry stays on the target during playback |
| Flights, shots, launches | Playback | Same strokes as the drafts. Return fire of air units is dashed. A launch flies to its target and does not return |
| Combat mark | Playback | A lightning bolt, `#F5C400` with a `#8A6D00` outline, on each hex where a fight is shown |
| Loss mark | Playback | An X, `#E53935` with an `#8E1C1A` outline and a little larger than the bolt, on each hex where a unit was lost |
| Dice chips | Playback | See [resolution-playback.md](resolution-playback.md) |

Every movement, ranged, strike and launch line has a casing, white at 80%, 1.5 px wider than the line on each side, so it reads on any terrain. Attack lines are 55% opaque and the reach outline 75%. Movement uses the moving seat's map color. A line never relies on color alone: attack lines differ by dash pattern and arrowhead, so seat 3's orange stays distinct from crimson.

Line widths and the dash lengths are measured in hexes, not pixels, so they scale with the zoom. A shader draws the dashes from the length along the line, so a moving outline needs no new mesh. Lines lie on the ground and follow the relief.

Empty means not drawn. There are no placeholders.

## Inputs and Responses

None. The map surface receives the pointer. See [input-map.md](input-map.md).

- When an aim turns off, or the selection can no longer support a reach, the reach outline stops.
- When the hover preview clears, its line stops.
- When playback ends, combat marks, dice chips and playback lines stop.

## States

- Hidden: the condition is false.
- Shown: the condition is true. A newer preview replaces the previous one.

## Invariants

- Another seat's queued orders are never drawn. Sight cue lines are not drawn either, because the host has no option for them.
- A line drawn for a draft is gone once the turn resolved, except marches, which stay while the standing order stays.
- Overlays never change the hex a click picks.
- Lines cross 180 degrees on the global map and follow the terrain column they start on.

## Strategic and Tactical Differences

Only strategic overlays exist in G4.1.

## Several Humans

Only this seat's drafts and orders are drawn. Enemy fire from a hidden hex draws only its effect on the target hex, and an enemy launch draws only its impact. See [resolution-playback.md](resolution-playback.md).

## Related Documents

- [order-lifecycle.md](order-lifecycle.md)
- [selection-model.md](selection-model.md)
- [../ui-style-guide.md](../ui-style-guide.md)

## Known Deviations

- A ferry is drawn as a direct line between its airports.
- City, transport and infrastructure place labels, sight cue lines and a draft battle march path come with later milestones.
- The reference draws lines at a fixed width on the screen (2.5 px, `ORDER_LINE_WIDTH`). The port's lines lie on the ground as ribbons, so their width follows the zoom, and the casing is a wider ribbon under the colored one.
- The client still draws movement lines in the brighter bar color, and the combat and loss marks as rings around the hex. The colors and pictures above replace them in G4.1, where the interface is compared with the reference.

## Open Questions

- The exact line widths in hexes are set when the lines are built and are measured on the proof's three zoom levels. The values go here then.

## Code Entry Points

`OrderLayer` and `PlaybackLayer` in `AgentWars.Godot/Terrain`, `RangePerimeter` in `AgentWars.Presentation/Orders`.
