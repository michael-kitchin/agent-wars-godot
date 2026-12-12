# Region vs Region

*Version 1.0, December 2026. How a new match is set up and when it ends, as built in the core. The reference's `region-vs-region.md`, `game-size-unit-caps.md` and `region-summary-1.md` are folded in, without their Electron parts.*

The only scenario is region against region: every seat has a home, and the match ends by knocking seats out. This document covers the start and the end. Combat resolution is in [combat-rules-v4.md](combat-rules-v4.md), and the seat rules for several humans are in [multiplayer-v1.md](multiplayer-v1.md).

Until the core passes its parity gate, the reference code at `v3.10.3` wins a disagreement about mechanics, and then the C# engine wins ([README.md](README.md)). Either way, the document gets fixed.

---

## Starting a Match

`MatchSetup.Create(map, request, random)` in `AgentWars.Core/Scenarios` is the only public way to start a match. It runs these steps in order:

1. **The seed.** A request may carry a seed. Without one, the match draws one from the game seed stream: `(uint)Math.Floor(draw * 2147483648)`, as the reference does.
2. **The seats** (`SeatResolution`). The request lists one seat for each side, in the order the host gives, and the count must be at least two and at most the map's own maximum (`MapProfile.MaxSides`, see [multiplayer-v1.md](multiplayer-v1.md), How Many Sides). Each seat gets a side code (`h1` to `h6` for humans and `a1` to `a6` for AIs, each numbered in seat order), a home, a cleaned nickname and, for an AI seat, a doctrine.
3. **The opening units** (`OpeningPlacement`), where each unit is born (`BirthOriginSelection`) and who controls what (`OpeningControl`), as below.
4. **The infrastructure.** The state starts with a copy of the map's strategic infrastructure, which later turns change.

### Homes

A home is a **side group** on a regional map and a **region** of the global map, and `HomeRegion` holds its ID, display name and hexes in cell order. A seat names its home by ID. A seat with no name takes the first home that no earlier seat holds. An unknown ID, and an ID that another seat holds, are refused with a message that says which. On a regional map the homes are the side groups of the map's manifest, and on the global map they come from the naming pack (see [terrain-pipeline.md](terrain-pipeline.md)). Global homes may share hexes.

### Doctrine

A human seat has no doctrine. An AI seat has a choice (aggressive, balanced, cautious or random) and the doctrine in force. A random choice draws once, from a stream seeded with `unchecked(seed + seatNumber * 104729)`, and indexes aggressive, balanced, cautious by `Math.Floor(draw * 3)`. The draw stays hidden from other seats until the match ends.

### Game Size and Unit Caps

The size changes only the per-side caps. `UnitCaps.ForSize` gives them, per side and per type:

| Size | Infantry | Armor | Naval | Air | Missile |
|---|---|---|---|---|---|
| Small | 12 | 8 | 8 | 6 | 2 |
| Default (medium) | 24 | 16 | 16 | 12 | 4 |
| Large | 36 | 24 | 24 | 18 | 6 |

A fortification and a credits item are not units and have no cap. A mercenary is a unit and does not count toward its cap.

---

## Opening Units

Each seat is placed in seat order, with one record of which seat holds which hex that all seats share. For each seat:

1. **Candidates** are the home's hexes that are on the map, in cell order, each with its center. A land candidate has any terrain but water and arctic. A naval candidate is water or coastal, so a coastal hex is both.
2. **The plan** is two infantry, two armor and one naval unit.
3. **Substitutes.** Without a naval candidate, each naval unit becomes an armor and an infantry, in place. Then, without a land candidate, every infantry and armor becomes a naval unit.
4. **Trimming.** Units over the cap are removed from the end of each type, and so are units whose type has no candidate.
5. **One is given up:** the last infantry. With no infantry, the last armor, and with no armor, the last naval unit.
6. **The target** of a type is the average latitude and the average longitude of its candidates, summed in cell order: the land candidates for infantry and armor, and the naval candidates for naval units. The reference averages raw longitudes even across the 180 degree meridian, and the port keeps that.
7. **Placing.** Infantry go first, then armor, then naval units. For each type the candidates are ranked by their squared distance to the target, hexes that another seat holds are left out, and unit `i` goes on hex `i` modulo the number of hexes. Units of one seat may share a hex. A seat with units to place and no hex left makes the start fail.
8. **The extra unit** (`FlexUnitPlacement`) is the first of these that has a candidate and room under the cap: air on a home hex with an airport, then armor on a land candidate, then infantry, then naval. Candidates go by latitude, longitude and cell, and the first hex that no unit stands on is taken, or the first of all when every hex is used. If another seat holds that hex, the seat gets no extra unit.

A hex that holds units of two seats makes the start fail. Units are numbered by type from 1 in the order placed, so a seat's IDs read `h1-i1`, `h1-t1`, `h1-t2`, `h1-n1`, `h1-a1`.

### Ties Between Two Opening Hexes

The reference ranks hexes by the distance to the average of all candidates. When a home has exactly two candidates, both are equally far from it, and the reference picks whichever came out smaller in the last digits of a floating-point number. C# gets other last digits, and Linux may get others again. The port rounds the squared distance to nine decimals and breaks a tie by the lower cell.

Six of the 215 combinations have a tie, and all six have exactly two candidates. The lower cell is the reference's answer in five. The sixth is the land of Central Thailand on the South-Eastern Asia map, where the reference puts `82658ffffffffff` ahead of the lower `8264a7fffffffff`. The port keeps that answer with one named constant, `ReferenceTieWinner` in `OpeningPlacement`, because behavior does not change before the parity gate. No other gap between two candidates is below 0.000001, and the reference gives the same order under Node and under its own Electron runtime.

---

## Where a Unit Was Born

`BirthOriginSelection` picks a tactical cell inside the hex that the unit starts on. The pool is the hex's urban cells in cell order, or else its cells that are not water. The index is the 32-bit FNV-1a hash (`StableHash`) of the text `seed:unitId`, modulo the size of the pool, with the numbers in the invariant culture. A hex with an empty pool, such as open sea, has no tactical cell, and its origin has the hex's own terrain and no country or area.

Otherwise the origin (`UnitOrigin`) holds the cell's terrain, whether it is urban, and its country and area. `CountryCode` is the area's code or else the country's, `AreaId` is the area's ID or else the country's name, and `AreaName` is the area's name or else the country's name.

## Opening Control

A hex whose infantry, armor and naval units all belong to one seat goes to that seat, and air does not count. Then every home hex that is in the home of exactly one seat goes to that seat, replacing the first answer. A hex in two homes keeps what the first step decided. A hex that nobody controls has no entry.

---

## Six Sides

The reference stops at four sides, so five and six have no recording to compare with. The core tests start six seats, three of them human, on Northern America and on the global map, with homes given by default: every seat has units, no hex holds two seats, and the codes are right. They need a playtest before they are called done ([multiplayer-v1.md](multiplayer-v1.md), How Many Sides).

---

## How You Win

The end of turn rules are `EndOfTurnRules.Decide` in `AgentWars.Core/Outcomes`, and [combat-rules-v4.md](combat-rules-v4.md) §14 states them. In short, a seat is knocked out when its home is lost, when it has no city hexes, or when its home has no urban cells left. `HomeLoss` measures the first: other seats and Neutral together must hold 80 percent of the home's original urban cells on the global map and 90 percent on a regional map (`MapProfile.HomeLossShare`). A home with no original urban cells is lost only when every hex is. `TurnLifecycle` in `AgentWars.Core/Turns` calls the rules at the end of each turn and stores the result.

Losing every unit does not by itself end the match, and a side with no units can still build. Tactical battles do not restate the home region victory.

## Related

- [combat-rules-v4.md](combat-rules-v4.md) §14, win conditions and knockout
- [terrain-pipeline.md](terrain-pipeline.md), the packs that hold the homes
- [multiplayer-v1.md](multiplayer-v1.md), seats, side codes and how many sides
