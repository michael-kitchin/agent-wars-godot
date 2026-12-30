# Region vs Region

*Version 1.0, December 2026. The maps, how a new match is set up and when it ends, as built in the core. The reference's `region-vs-region.md`, `game-size-unit-caps.md` and `region-summary-1.md` are folded in, without their Electron parts.*

The only scenario is region against region: every seat has a home, and the match ends by knocking seats out. This document covers the start and the end. Combat resolution is in [combat-rules-v4.md](combat-rules-v4.md), and the seat rules for several humans are in [multiplayer-v1.md](multiplayer-v1.md).

The C# engine wins a disagreement about mechanics. The core passed its parity gate on December 19, 2026, and until then the reference code at `v3.10.3` won ([README.md](README.md)). Either way, the document gets fixed.

---

## The Maps

A match is played on the global map or on one of 23 regional maps. `MapCatalog` lists their IDs and resolutions, and the rest comes from each map's packs ([terrain-pipeline.md](terrain-pipeline.md), How the Loader Reads the Packs). The tables below are copied from the region manifests and from `MapCatalog.Global`. The manifests win if a table drifts.

### Homes and Sizes

The resolutions are strategic, then tactical. The number after each home is its land hexes. A map takes at most one side for each home, up to six.

| ID | Map | Resolutions | Strategic hexes | Homes (land hexes) |
|---|---|---|---|---|
| `global` | Global | 1 and 4 | 842 | One for each home region, at most 6 sides |
| `australia_new_zealand` | Australia and New Zealand | 2 and 5 | 345 | Tasman (Victoria, Tasmania, NZ) (TVTNZ) (20); New South Wales & ACT (12); Queensland, NT, WA & SA (106) |
| `caribbean` | Caribbean | 3 and 6 | 409 | Puerto Rico & the Leeward Islands (13); Hispaniola (21); Cuba, Jamaica & the Bahamas (70); Southern Antilles & Trinidad (18) |
| `central_america` | Central America | 3 and 6 | 608 | NW Mexico (87); NE Mexico & the Bajio (27); Central & western Mexico (CWM) (23); Southern Mexico & the isthmus (124) |
| `central_asia` | Central Asia | 3 and 6 | 301 | Kazakhstan & northern Kyrgyzstan (201); Tashkent, Ferghana & Tajikistan (22); Western Uzbekistan & Turkmenistan (63) |
| `eastern_asia` | Eastern Asia | 2 and 5 | 276 | Japan (31); Korea, Manchuria & Inner Mongolia (40); North China, the northwest & Mongolia (66); South & east China, Taiwan (SECT) (54) |
| `eastern_europe` | Eastern Europe | 2 and 5 | 377 | Central & northwestern Russia (CNWR) (42); Ukraine, Belarus, Moldova, Romania & Bulgaria (15); Volga Russia (16); Urals, Siberia & Far East (183); Poland, Czechia, Slovakia & Hungary (7) |
| `horn_and_great_lakes` | Horn and Great Lakes | 3 and 6 | 413 | Eritrea, Tigray, Djibouti & the Somali lands (135); Ethiopia (57); Kenya (46); Great Lakes & South Sudan (72) |
| `libya_egypt_sudan` | Libya, Egypt, and Sudan | 3 and 6 | 337 | Libya (95); Lower Egypt (26); Upper Egypt & Sudan (153) |
| `maghreb` | Maghreb | 3 and 6 | 357 | Morocco (55); Tunisia & eastern Algeria (25); Western & central Algeria (WCA) (177) |
| `middle_africa_north` | Middle Africa North | 3 and 6 | 242 | Northern Cameroon & Chad (107); Gabon, Equatorial Guinea & coastal Cameroon (37); Central & western Cameroon (CWC) (23); Central African Republic (48) |
| `middle_africa_south` | Middle Africa South | 3 and 6 | 346 | Katanga & Kasai (55); Angola (99); Northern & western DR Congo, Congo (NWDRCC) (139) |
| `northern_america` | Northern America | 2 and 5 | 305 | Northeast, Mid-Atlantic, Quebec & Maritimes (43); South Atlantic (12); South Central (22); Great Lakes & Ontario (20); Mountain, Plains & Prairies (63); Pacific & British Columbia (27) |
| `northern_europe` | Northern Europe | 3 and 6 | 517 | Southern Britain (19); Northern Britain & Ireland (41); Nordic & Baltic (208) |
| `south_america` | South America | 2 and 5 | 514 | Southeast Brazil (17); Venezuela, Colombia, Ecuador & the Guianas (49); Central & northern Brazil, Paraguay (CNBP) (89); Argentina & Uruguay (53); Chile, Bolivia & Peru (51) |
| `south_eastern_asia` | South-Eastern Asia | 2 and 5 | 272 | Central Thailand (2); Myanmar, northern Thailand & Indochina (25); Malaysia, southern Thailand, Brunei & the Philippines (28); Indonesia & Timor-Leste (75) |
| `southern_africa` | Southern Africa | 3 and 6 | 371 | Gauteng & Limpopo (10); Highveld (23); East (30); Cape & neighbours (156) |
| `southern_asia_east` | Southern Asia East | 3 and 6 | 473 | South India, Chhattisgarh & Sri Lanka (86); North & East India, Bangladesh, Nepal, Bhutan (NEIBNB) (104); West India (48); Central India (77) |
| `southern_asia_west` | Southern Asia West | 3 and 6 | 305 | Northern & western Iran (NWI) (40); Southern & eastern Iran (SEI) (103); Pakistan & Afghanistan (117) |
| `southern_east_africa` | Southern East Africa | 3 and 6 | 304 | Zambia (52); Tanzania (73); Mozambique & Malawi (76); Zimbabwe (26) |
| `southern_europe` | Southern Europe | 3 and 6 | 307 | Portugal & western Spain (38); Eastern Spain (27); Northwestern Italy (8); Venetia, the Balkans & Greece (55); Southern Italy (21); Central Italy (15) |
| `west_africa_coast` | West Africa Coast | 3 and 6 | 390 | Western Nigeria (14); Northern & eastern Nigeria (NEN) (69); Western Ghana to Senegal (145); Ghana, Togo & Benin (41) |
| `western_asia_north` | Western Asia North | 3 and 6 | 261 | Western Turkey (39); Eastern Turkey & Caucasus (53); Iraq & Kuwait (36); Levant & Cyprus (25) |
| `western_europe` | Western Europe | 3 and 6 | 272 | Southern & eastern Germany, Austria, Switzerland (SEGAS) (30); Netherlands & northern Germany (22); Southern France (30); Northern France & Belgium (35) |

### Costs and Limits

`MapRules` holds these numbers. Costs are in production points, and are the costs with the Step losses option off; with it on, as a new match has it, `StrengthPrices` raises them ([combat-rules-v4.md](combat-rules-v4.md), §2). The minimums are the urban cells that a hex needs to build armor, air and naval units. Advanced is the urban cell count for missiles and advanced tech, a strike is the urban cells that one strategic hit destroys, and range is a missile's range in hexes. [combat-rules-v4.md](combat-rules-v4.md) §2 and §8 state the rules that use them.

| ID | Infantry | Armor | Naval | Air | Missile | Minimums | Advanced | Strike | Range |
|---|---|---|---|---|---|---|---|---|---|
| `global` | 20 | 40 | 100 | 60 | 200 | 2/5/10 | 21 | 9 | 12 |
| `australia_new_zealand` | 9 | 18 | 45 | 27 | 90 | 2/3/5 | 10 | 4 | 8 |
| `caribbean` | 12 | 24 | 60 | 36 | 120 | 3/5/6 | 12 | 5 | 10 |
| `central_america` | 11 | 22 | 55 | 33 | 110 | 3/5/7 | 9 | 5 | 11 |
| `central_asia` | 18 | 36 | 90 | 54 | 180 | 3/5/10 | 15 | 8 | 9 |
| `eastern_asia` | 30 | 60 | 150 | 90 | 300 | 3/9/16 | 36 | 15 | 7 |
| `eastern_europe` | 17 | 34 | 85 | 51 | 170 | 3/6/10 | 15 | 8 | 14 |
| `horn_and_great_lakes` | 11 | 22 | 55 | 33 | 110 | 3/6/8 | 10 | 5 | 10 |
| `libya_egypt_sudan` | 14 | 28 | 70 | 42 | 140 | 2/5/6 | 15 | 6 | 12 |
| `maghreb` | 19 | 38 | 95 | 57 | 190 | 4/7/10 | 21 | 9 | 10 |
| `middle_africa_north` | 9 | 18 | 45 | 27 | 90 | 3/4/5 | 8 | 4 | 9 |
| `middle_africa_south` | 8 | 16 | 40 | 24 | 80 | 2/4/5 | 6 | 4 | 10 |
| `northern_america` | 20 | 40 | 100 | 60 | 200 | 2/6/11 | 20 | 9 | 8 |
| `northern_europe` | 25 | 50 | 125 | 75 | 250 | 3/6/11 | 26 | 11 | 13 |
| `south_america` | 10 | 20 | 50 | 30 | 100 | 2/4/6 | 9 | 4 | 10 |
| `south_eastern_asia` | 9 | 18 | 45 | 27 | 90 | 2/3/5 | 7 | 4 | 7 |
| `southern_africa` | 17 | 34 | 85 | 51 | 170 | 3/6/9 | 13 | 8 | 8 |
| `southern_asia_east` | 20 | 40 | 100 | 60 | 200 | 3/8/11 | 18 | 9 | 10 |
| `southern_asia_west` | 35 | 70 | 175 | 105 | 350 | 6/10/19 | 34 | 16 | 11 |
| `southern_east_africa` | 10 | 20 | 50 | 30 | 100 | 3/4/6 | 9 | 4 | 8 |
| `southern_europe` | 40 | 80 | 200 | 120 | 400 | 5/12/19 | 41 | 19 | 9 |
| `west_africa_coast` | 16 | 32 | 80 | 48 | 160 | 2/5/9 | 15 | 7 | 10 |
| `western_asia_north` | 20 | 40 | 100 | 60 | 200 | 3/7/12 | 19 | 10 | 8 |
| `western_europe` | 60 | 120 | 300 | 180 | 600 | 7/17/31 | 59 | 26 | 5 |

---

## Starting a Match

`MatchSetup.Create(map, request, random)` in `AgentWars.Core/Scenarios` is the only public way to start a match. It runs these steps in order:

1. **The seed.** A request may carry a seed. Without one, the match draws one from the game seed stream: `(uint)Math.Floor(draw * 2147483648)`, as the reference does.
2. **The seats** (`SeatResolution`). The request lists one seat for each side, in the order the host gives, and the count must be at least two and at most the map's own maximum (`MapProfile.MaxSides`, see [multiplayer-v1.md](multiplayer-v1.md), How Many Sides). Each seat gets a side code (`h1` to `h6` for humans and `a1` to `a6` for AIs, each numbered in seat order), a home, a cleaned nickname and, for an AI seat, a doctrine. A seat that is neither human nor AI is refused.
3. **The opening units** (`OpeningPlacement`), where each unit is born (`BirthOriginSelection`) and who controls what (`OpeningControl`), as below.
4. **The infrastructure.** The state starts with a copy of the map's strategic infrastructure, which later turns change.

### Homes

A home is a **side group** on a regional map and a **region** of the global map, and `HomeRegion` holds its ID, display name and hexes in cell order. A seat names its home by ID. A seat that names no home takes the first one that no earlier seat holds, and Antarctica, Micronesia or Polynesia only when nothing else is left, because their hexes hold no urban cell. An unknown ID, and an ID that another seat holds, are refused with a message that says which.

On a regional map the homes are the side groups of the map's manifest, and on the global map they come from the naming pack (see [terrain-pipeline.md](terrain-pipeline.md)). Global homes may share hexes.

### Doctrine

A human seat has no doctrine. An AI seat has a choice (aggressive, balanced, cautious or random) and the doctrine in force. Any other value is refused.

A random choice draws once, from a stream seeded with `unchecked(seed + seatNumber * 104729)`, and indexes aggressive, balanced, cautious by `Math.Floor(draw * 3)`. The draw stays hidden from other seats until the match ends.

### Nicknames

`Nicknames` cleans the name in a request. It keeps letters, marks, numbers, spaces, periods, apostrophes and hyphens, joins repeated spaces, and cuts the name at 16 characters. A name that could be misread in a sentence is dropped whole: "you", "your", "neutral", or any name that contains " lost ", " took " or " and ".

A seat with no name left stores none, and the code that shows names will supply a default. An AI seat also stores none when its name equals the short name of its home (`ShortSideName`), because that is what it is called anyway.

### Settings

`MatchSettings` holds the game size, the win rule, whether fog of war is on, and the bonus levels with the starting month (`MatchBonuses`). `VictorySettings.ForRequest` gives last side standing no turn limit. For most city hexes at the turn limit it takes 20, 30, 40, 50 or 100 turns, and any other number becomes 50. `MatchSetup.Create` applies it to every request. The bonuses and the other match options arrive with the rules that read them.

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

A hex that holds units of two seats makes the start fail.

### Unit IDs

A unit's ID is its seat's side code, a hyphen, a letter for its type and a number (`UnitId`). The letters are `i` for infantry, `t` for armor, `n` for naval, `a` for air and `m` for missile. Units are numbered by type from 1 in the order placed, so a seat's IDs read `h1-i1`, `h1-t1`, `h1-t2`, `h1-n1`, `h1-a1`.

### Ties Between Two Opening Hexes

The reference ranks hexes by the distance to the average of all candidates. When a home has exactly two candidates, both are equally far from it, and the reference picks whichever came out smaller in the last digits of a floating-point number. C# gets other last digits, and Linux may get others again. The port rounds the squared distance to nine decimals and breaks a tie by the lower cell.

Six of the 215 combinations have a tie, and all six have exactly two candidates. The lower cell is the reference's answer in five. The sixth is the land of Central Thailand on the South-Eastern Asia map, where the reference puts `82658ffffffffff` ahead of the lower `8264a7fffffffff`. The port keeps that answer with one named constant, `ReferenceTieWinner` in `OpeningPlacement`, because behavior did not change before the parity gate. The gate has passed, so removing the constant is allowed now, and it belongs with the bug fixes of G8.2, because it changes an opening. No other gap between two candidates is below 0.000001, and the reference gives the same order under Node and under its own Electron runtime.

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

The end of turn rules are `EndOfTurnRules.Decide` in `AgentWars.Core/Outcomes`, and [combat-rules-v4.md](combat-rules-v4.md) §14 states them. In short, a seat is knocked out when its home is lost, when it has no city hexes, or when its home has no urban cells left.

`HomeLoss` measures the first: other seats and Neutral together must hold 80 percent of the home's original urban cells on the global map and 90 percent on a regional map (`MapProfile.HomeLossShare`). A home with no original urban cells is lost only when every hex is.

Losing every unit does not by itself end the match, and a side with no units can still build. Tactical battles do not restate the home region victory.

### The Turn Lifecycle

A match is in one of three phases: planning, resolving or ended. `TurnLifecycle` in `AgentWars.Core/Turns` is the only code that moves it between them, and it refuses a call that comes in the wrong phase.

- **`BeginResolution`** moves a match from planning to resolving.
- **`FinishTurn`** decides the outcome, stores the knockouts and places, applies the knockouts, and adds one to the turn number. The match goes back to planning, or ends when there is a result. The turn number also rises on the last turn.
- **`EndByHost`** ends a match early, during planning. It ranks the active seats by city hexes, knocks nobody out, and leaves the turn number as it is. A seat wins only when it is alone in first place.

## Related

- [combat-rules-v4.md](combat-rules-v4.md) §14, win conditions and knockout
- [terrain-pipeline.md](terrain-pipeline.md), the packs that hold the homes
- [multiplayer-v1.md](multiplayer-v1.md), seats, side codes and how many sides
