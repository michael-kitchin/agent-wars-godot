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
| Hover route | Units are selected, no aim is on, and the pointer is over a hex | The route that a double-click would order, for every selected unit, hex by hex along the path the units will take, as the March row says. It has one line for each hex that units start from, drawn for the unit with the shortest solid part, or one for each unit when land and naval units are mixed. Solid for the part covered this turn, dashed beyond. An air route is solid all the way. When any selected unit cannot be ordered there, no line shows and a plain X of 8 px arms stands on the hovered hex. A unit that already stands on the hovered hex draws nothing and refuses nothing. A missile shows no preview |
| Aim line | A ranged, strike, air-drop or launch aim is on, units are selected, and the pointer is over a hex | The line that a double-click would order, as the reference draws it while aiming. When every selected unit can take the order, one arrow runs from each hex that selected units stand on to the hovered hex, in the stroke of the queued order of that kind: solid for a ranged attack, dashed and arcing for a strike or a drop, dotted and arcing for a launch. Shooters on one hex share an arrow, and a shooter on the hovered hex has none. When any cannot, no arrow shows and the same X as the hover route stands on the hovered hex. In a battle the same rules apply to the cells of the battle, and a cell outside its footprint shows nothing |
| March | A standing order of this seat | This seat's map color. It follows the stored route hex by hex from the unit (`StandingOrder.RouteSegments`), as the reference does and as a battle's march does, and lies on the ground. Solid to where this turn ends, dashed beyond (`StandingOrder.TurnEnds`). The dashes flow toward the target, and a pale band flows along the solid part. The hover preview does not flow |
| Ferry | A ferry draft | This seat's map color, one line from the unit's hex to the target airport that rises in an arc, with an arrowhead. A pale band flows along it. The hover preview arcs and does not flow |
| Ranged attack | A draft | Crimson, solid, with an arrowhead |
| Air strike | A draft | Crimson, dashed, with an arrowhead, rising in an arc |
| Missile launch | A draft | Crimson, dotted, with an arrowhead, rising in an arc |
| Air drop | A draft | Drawn as an air strike. The infantry stays on the target during playback |
| Flights, shots, launches | Playback | Same strokes as the drafts. Return fire of air units is dashed. A launch flies to its target and does not return. Outbound and return flights and launches rise in an arc, and the flying piece follows it. Shots lie on the ground |
| Combat mark | Playback | A lightning bolt, `#F5C400` with a `#8A6D00` outline, on each hex where a fight is shown |
| Loss mark | Playback | An X, `#E53935` with an `#8E1C1A` outline and a little larger than the bolt, on each hex where a unit was lost |
| Dice chips | Playback | See [resolution-playback.md](resolution-playback.md) |

Every movement, ranged, strike and launch line has a white casing on both sides, 80% opaque, so it reads on any terrain. Attack drafts, the aim line and the hover route are 55% opaque, the reach outline 75%, and every other line is solid color. Movement uses the moving seat's map color. A line never relies on color alone: attack lines differ by dash pattern and arrowhead, so seat 3's orange stays distinct from crimson.

Ground routes (marches, ranged attacks, shots and the reach outline) lie on the ground and follow the relief. Flights, strikes, air drops, missile launches and ferries rise in an arc over the straight line between their ends: a parabola whose peak is 0.22 of that distance, between 4 and 24 world units (`FlightArc`), never under the ground. Their sizes are parts of a hex's width and not pixels, so they scale with the zoom (`OrderLineWidths` and `OrderLineLook`):

| Part | March, ferry, reach outline | Ranged attack, air strike, air drop, missile strike |
|---|---|---|
| Line | 0.045 | 0.05625 |
| Casing, on each side of the line | 0.0175 | 0.021875 |
| Arrowhead | 0.165 long and 0.18 wide | 0.20625 long and 0.225 wide |

The attack lines are a quarter wider than the movement lines, in planning and in playback, the air strike's return leg included (`OrderLineWidths`). The patterns are the same for both:

| Pattern | Share of a hex's width |
|---|---|
| Dashed | 0.24 on, 0.18 off |
| Dotted | 0.07 on, 0.13 off |

Empty means not drawn. There are no placeholders.

## Inputs and Responses

None. The map surface receives the pointer. See [input-map.md](input-map.md).

- When an aim turns off, or the selection can no longer support a reach, the reach outline stops.
- When the hover preview clears, its line stops. The same holds for the aim line.
- When playback ends, combat marks, dice chips and playback lines stop.

## States

- Hidden: the condition is false.
- Shown: the condition is true. A newer preview replaces the previous one.

## Invariants

- Another seat's queued orders are never drawn. Sight cue lines are drawn for an observer only, and never while a human still plays.
- A line drawn for a draft is gone once the turn resolved, except marches, which stay while the standing order stays.
- Overlays never change the hex a click picks.
- Lines cross 180 degrees on the global map and follow the terrain column they start on.

## Strategic and Tactical Differences

A battle that the player fights draws the same overlays on its own map: the lines of the orders, the hover preview, the reach outline and the aim line while aiming, and the mark on a cell that a march cannot reach.

A march shows a solid line for this beat and a dashed one, along the planned way, for the beats after it. Units of one stack that march to different cells each show their own line.

## Several Humans

Only this seat's drafts and orders are drawn. Enemy fire from a hidden hex draws only its effect on the target hex, and an enemy launch draws only its impact. See [resolution-playback.md](resolution-playback.md).

## Related Documents

- [order-lifecycle.md](order-lifecycle.md)
- [selection-model.md](selection-model.md)
- [../ui-style-guide.md](../ui-style-guide.md)

## Known Deviations

- **Widths follow the zoom,** because the lines lie on the ground as ribbons. The reference draws them at 2.5 px (`ORDER_LINE_WIDTH`) at every zoom, with 1.5 px of casing on each side. The port's movement lines are half as wide as they were, by the owner's request of December 25, 2026, so they hide less of a busy map. The ranged attack, air strike, air drop and missile lines are a quarter wider than that again, a partial return of the halving for these kinds by the owner's request of December 26, 2026, because they read too thin. A piece is 4 world units wide (radius 2.0), so a movement line is 0.11 of its width and an attack line 0.14, against the reference's 2.5 px line on a unit circle of radius 18 px (`UNIT_RADIUS`), which is 0.07. The reach outline keeps the movement width, and the sight lines keep theirs.
- **A ferry is one straight line** from its start to its target. The stops on the way are not drawn.
- **Marks move.** The reference's bolt and X are still pictures. Here each one pops in (scale 0 to 1.18 in 0.12 s, back to 1.0 at 0.24 s), flashes a soft white glow that fades by 0.25 s, then pulses by 5 percent every 0.8 s. A mark keeps its own clock from when it first showed, so it does not pop in again when another mark comes or goes. The lit 3D map needs a sign of where a fight happened that the eye catches at a distance, and a still picture does not stand out on raised ground. `effects-off=markmotion` restores the still marks, and so does Reduce motion ([settings.md](settings.md)).
- **Flowing lines.** The reference's lines are still. A march line's dashes flow toward the target at 1.5 world units a second, half the reach outline's speed, and its solid part and a ferry's carry a pale band, 1.2 units long every 6, that flows the same way. Electron shows each order as one static stroke, and the flow shows at a glance which lines are live orders and which direction they run. Hover previews, ranged attacks and playback shots stay still. `effects-off=routeflow` stops the new flow, and so does Reduce motion.
- **Arcs.** Electron draws flights, strikes and missiles as flat lines on a flat map. On the raised map a line along the ground would hide behind hills and look like a march, so these lines rise in an arc, and their pieces follow it during playback. An air unit's glide in the movement stage stays on the ground, because playback draws no line for it.
- **Marks.** The lightning bolt and the X are pictures that face the camera, 0.36 and 0.42 of a hex wide, where the reference's are 35.2 and 41.6 px at every zoom.
- **Later milestones.** The city, airport and seaport marks and the city names are drawn with the map surface ([map-surface.md](map-surface.md)). Sight cue lines are the first stage of a turn's playback ([resolution-playback.md](resolution-playback.md)).

## Open Questions

None.

## Code Entry Points

`OrderLayer`, `OrderLineLook` and `PlaybackLayer` in `AgentWars.Godot/Terrain`, `RangePerimeter` and `AimRoutes` in `AgentWars.Presentation/Orders`, `BattleAimRoutes` in `AgentWars.Presentation/Battles/Planning`.
