# Hex Tooltips

The information tooltip that follows a hovered hex, and the short order-feedback tips that replace it.

## Purpose

Tell the player what a hex contains, and why a hovered order is blocked or changed by terrain, weather or target cover, without opening a panel. It follows Electron's [hex-tooltips.md](https://github.com/michael-kitchin/agent-wars/blob/v3.10.3/doc/ux/hex-tooltips.md). This version builds the hex tooltip, the blocked tip and the effects tip, with the opponents and the odds of a legal ranged aim, for the world map, for a battle that the player fights and for one that an observer watches. What the battle's tips leave out is listed under Known Deviations.

## Availability

The hex tooltip shows in a match and in a replay while the pointer rests on a hex, in planning and during a turn's playback. It does not show:

- over a panel, the console, the top bar or a dialog;
- while the stack callout, the build popup or the Settings dialog is open;
- while a button is held, so a drag or a turn of the camera never shows it;
- while a unit is selected and no turn plays back, unless Shift is held, because the pointer is then aiming and the order tips take the hex, except on a piece that stands alone on its hex or cell, which still shows that unit's tip;
- while a control tip shows.

## Information Displayed

- One panel in the style of the control tip, at most 180 px wide, 12 px type, 12 px right of and below the pointer.
- The first line is the hex's code in bold, `(AB)`, then its place caption from the naming packs: states, countries or water, each country with its flag, a heading in bold with a colon. When the hex has no caption the code shares a line with the first section.
- Then these lines, each with a bold label, set apart by a half-line gap, and left out where Electron leaves them out: **Control**, **Production**, **Fortified**, **Tech**, **Features**, **Terrain**, **Weather**, **Effects**.
- **Control** names the controller as the top bar names a side (`Human`, `W. Turkey`, `Neutral`). On a home hex it adds ` (home)` when the controller is the home's side, ` ({name} home)` when another holds it, and ` ({names} homes)` when homes overlap. A hex that nobody holds reads `Neutral` where the viewer sees it. A hex that is not a home reads `Unknown` where fog hides it, whoever held it when the viewer last saw it. A home hex always names its homes.
- **Production** is the production sign and the hex's current city count per turn, or `(none)` for no cities and for a neutral border hex.
- **Fortified** reads `N of M city cells` (`city cell` for one) when the hex is fortified and the viewer has explored it.
- **Tech** shows the tier icon and `Basic` or `Advanced` from the hex's printed city count, when the tech bonus is on. Rubble does not change it, and fog does not hide it.
- **Features** reads `Airports (N), Seaports (N)` of an explored hex. A land hex whose seaport has no water or coast next to it reads `Seaports (no sea access)` in place of the count. A hex with neither has no line.
- **Terrain** is the mix inside the hex: each kind's chip and its rounded share, at most three entries, the rest folded into `Other`. The chip is the map's own color for the kind.
- **Weather** shows the icon and `Mild`, `Rain`, `Snow` or `Heat` when the weather bonus is on and the viewer has explored the hex.
- **Attrition** follows Weather when step losses and the weather bonus are on, the viewer has explored the hex, the hex is not water, where no unit that rolls can stand, and its weather is rain, snow or heat. It reads `N% for infantry and armor without a {weather} bonus`, or `none here (city shelter)` when the viewer controls a city that shelters the hex.
- **Effects** leads with the double-down icon and `Armored Movement` on a rugged, arctic or city hex, then the cover: up or double-up arrow and `Ground & Naval Cover` and `Air Cover`.
- Numbers are grouped with commas whatever the machine's culture.

## Inputs and Responses

- The tip opens after 1 s at rest. Moving more than 6 px before it opens starts the wait again, and so does moving onto another hex.
- A press, a key, the wheel and a loss of window focus hide it. Shift and the other modifier keys alone do not.
- Text is made once per hex and view, when the wait ends, and again when a new view arrives while it shows.
- A viewer sees only what its seat's view holds: an unexplored hex shows no features, fortification or weather, and a hex seen earlier shows its last known state.

## Order Tips

While a unit is selected, no turn plays back and Shift is up, the same one-second rest shows a tip about the order that a double-click would give, for a march, a ferry, a ranged attack, an air strike, an air drop or a missile launch. The pointer is read for every aim, though the route preview exists only without an aim.

- **Blocked** reads `Blocked:` in bold, then the reason. A land unit with no land mass at the hex, and a ship that cannot berth, name the hovered terrain with its chip. A missing route reads `Unreachable`. A ferry reads `Range` or `Invalid`. A ranged attack reads `Range`, `Mountain` or `No Target`, and an air strike or drop one of the short reasons of Electron's list. A missile shows its reason as the rules wrote it. A mixed selection of air and ground units has no tip. It follows the pointer, hides 1.5 seconds after the pointer stops, and shows again one rest after the pointer moves.
- **Effects** shows only where something changes the order. A march reads `Slower:` with the weather that slows a selected unit and, for armor, Urban, Mountain and Arctic for the stop hexes the route enters, sorted Urban first and Snow, Rain, Heat last. A ferry reads `Effects:` and Snow when snow shortens the hop. A ranged attack and an air strike read `Effects:` with the weather that weakens them, then `Cover:` when an enemy that the viewer sees stands on the target and has cover against the shot. A cover from the rugged or city flag leads with an arrow and the flag's name. A missile launch has none. It stays while the pointer is on the hex.
- A hex that holds an enemy the viewer cannot see reads as an empty hex.

## States

Hidden, waiting and showing. A control tip, a popup, a press or aiming an order return it to hidden.

## Invariants

- Fog never reveals ownership the viewer has not earned.
- A hex that has no caption never gets an invented name.
- The text reads the seat's view only, never the host's state.

## Strategic and Tactical Differences

The tips serve the strategic map and the cells of a battle that the player fights ([tactical-battle-controls.md](tactical-battle-controls.md)). A battle cell's tip has these lines:

- the code of the battle's hex and the cell's code in the battle, in bold, such as (E8.PG), then the cell's place name with its countries' flags. The name is the reference's tactical caption: up to five cities by scale rank, each with its state in brackets, when they name every state and country of the cell, else the states, the countries or the water, as for a world hex. It is worked out for the cells of an open battle only (`TacticalPlaces`);
- **Features:** Airport, Seaport, Road and Rail;
- **Terrain:** the cell's kind, then Urban, Rubble or Fortified urban;
- **Weather,** while the weather bonus is on;
- **Effects:** what the cell's ground does to movement and range, such as `All Movement` and `Infantry Range`, with an up arrow for a help and a down arrow for a hindrance, then the ground and naval cover and the air cover.

It has no Control, Production or Tech line.

In a battle that the player fights, the pointer on the piece of a cell that holds one sub-unit shows that sub-unit's tip (`BattleHexTooltip.SubUnitTip`), with units selected or not. It is the parent unit's tip as on the world map, with two lines of its own above the Bonuses: "Sub-unit:" with the name that the battle's rows and reports write, such as "1st Infantry (02)", and, with step losses on, "Strength:" with that sub-unit's hits left out of its hits and the damage mark, such as "2/3", with no repair price. A missile has the name line and no strength line. While a selection is aiming at that cell and the order has a tip, such as the reason that it is blocked, that tip stands above the unit's in one panel. A cell that holds several sub-units shows theirs from the rows of the stack callout ([stack-callout.md](stack-callout.md)).

A battle that an observer watches has the hex tip with the lone sub-unit's tip below it, and no order tips, because the observer holds no units to order. An observer has no stack callout in a battle, so a cell that holds several sub-units shows the hex tip alone. While units are selected, the order tips work as on the world map, with the opponents and the odds of a legal ranged aim.

## Several Humans

Each client describes hexes from its own seat's view. An observer of every side and a replay see every hex as explored.

## Related Documents

[control-tooltips.md](control-tooltips.md), [map-surface.md](map-surface.md), [selection-panel.md](selection-panel.md), [order-lifecycle.md](order-lifecycle.md), [input-map.md](input-map.md).

## Known Deviations

- **The Attrition line** is not in the reference. It forecasts weather attrition, which the user asked for.

- **A finished match** names the last turn played in its result and top bar, while this tooltip, the weather icons and the selection panel still use the date of the turn after it. This is the user's decision.
- An opponent line starts with the side's numbered flag and the bold side name with a colon, and a named unit shows its origin flag. The list names every other seat, including another human, where Electron has one human only, and not Neutral, as in the reference.
- The group token of an opponent line, such as `4x Infantry`, shows the type's picture and not the reference's token in the side's colors, because a tip run carries no seat color and the picture reads on the tip's dark ground.
- A press hides an effects tip as well as a blocked one, where Electron keeps the effects tip up.
- Electron's strategic tooltip has no production queue line, and this one has none.
- Terrain chips use the map's ground colors, so a chip always matches the map. Electron's chips use its own legend colors.
- The piece of a hex with one unit shows the Bonuses tip in place of the hex tip ([stack-callout.md](stack-callout.md)).
- The tooltip in a replay uses the same code with every side visible, and the automated driver could not open a recording to try it.
- The Shift key could not be tried with the automated driver. Holding it while a unit is selected is covered by reading the code only.

## Open Questions

None.

## Code Entry Points

`BattleHexTooltip` and `BattleTerrainEffects` in `AgentWars.Presentation/Battles/Planning`; `HexTooltip`, `HexTooltipContext`, `HexTooltipControl`, `HexTooltipProduction`, `HexTooltipTerrain`, `TipIcons` and `TipRun` in `AgentWars.Presentation/Tooltips`; `OrderTips`, `OrderBlockTip`, `OrderEffectsTip` and `OrderTipLabels` in `AgentWars.Presentation/Tooltips`; `RouteRefusals` in `AgentWars.Core/Movement`; `HexTips` in `AgentWars.Godot/Play`; `TooltipLayer`, `IHexTipSource` and `TipPictures` in `AgentWars.Godot/Chrome`.
