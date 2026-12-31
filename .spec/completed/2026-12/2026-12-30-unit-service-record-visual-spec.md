# Unit Service Record: Visual Spec

## Purpose

Units now survive hits, so they live long enough to have a past. This document describes a short **Service** section at the bottom of the unit tip that tells that past: how long the unit has served, what it has fought, how far it has gone, and which cities it has to its name. It also describes one line in the turn report for each unit a player loses.

Rank also earns a unit two small benefits: long-serving units shrug off the weather and cost less to repair. They make a veteran worth protecting without making it hit harder.

The aim is drama. A player should be able to glance at a worn stack, rest the pointer on one piece, and read a small story.

This is a visual spec. It says what the player should see and what each number means. It does not say which types, tables or classes to change. A code-level spec will be written from this one.

## How To Read This Document

Read the whole document before changing anything. Then open every image under Supporting Media and keep them open while you work. When the text and an image seem to disagree, the text wins, and you should say so in your summary.

Three rules apply everywhere:

- **Rank gives two benefits and nothing else.** They are set out under What Rank Gives. Apart from those two, the record is for reading only. No count or honor changes a die roll, a price, a movement budget or sight.
- **Nothing above the new section changes.** The Unit, DOB, Mercenary and Strength lines and the Bonuses section stay exactly as they are today.
- **A line with nothing to say is left out.** The tip never shows a zero, a dash or "None" in the Service section.

## Supporting Media

All paths are relative to this file. The media folder is `2026-12-30-unit-service-record-media/`.

| File | What It Shows |
|---|---|
| `current-tip.png` | The unit tip as it is today, from the running client. |
| `service-air-veteran.png` | The whole tip of a long-serving air unit, with the new section. Start here. |
| `service-new-unit.png` | A unit formed this turn. |
| `service-by-type.png` | The Service section alone for infantry, armor, naval and a mercenary, with the Benefit row where rank has earned one. |
| `service-enemy-unit.png` | An enemy unit during a match, which shows no Service section. |
| `service-loss-report.png` | The turn report's lines for lost units. |

The pictures are drawn in a browser to show content, order and wording. They are not pixel references. The tip keeps the client's own type, colors, padding, border and width, as `current-tip.png` shows them.

## Terms

- **Unit tip:** the tip that today holds the Unit, DOB, Mercenary and Strength lines and the Bonuses section. The UX documents call it the Bonuses tip. It shows on a unit's origin flag in the stack callout and the selection panel, and on the piece of a hex that holds one unit.
- **Record:** everything this document says a unit remembers about itself.
- **Fight:** one turn in which the unit took part in combat, as defined under What Counts.
- **Fight under fire:** a fight in which the unit itself was at risk, as defined under What Counts. Rank comes from these.
- **Home:** the unit's birth hex, the one its Origin line already names.

## The Service Section

### Where It Sits

The section is the last thing in the unit tip. A section gap separates it from the Bonuses section, the same gap that separates Bonuses from the lines above it. Its heading is **Service:** in the style of the **Bonuses:** heading.

### Its Rows

Each row is a bold label, a colon and plain text, in the style of the DOB row. The rows always appear in this order:

| Row | Example | Shown For | Shown When |
|---|---|---|---|
| Rank | `Veteran · 14 months` | Every type but missile | Always |
| Benefit | `No weather losses, half-price repair` | Every type but missile | The unit's rank gives it at least one benefit in this match |
| Record | `9 fights, 3 kills, 4 hits taken` | Every type but missile | The unit has at least one fight, kill or hit |
| Farthest | `11 hexes from Lyon` | Infantry, armor | It has been at least 1 hex from home |
| Drops | `2` | Infantry | It has landed in at least one air drop |
| Sealift | `9 units landed` | Naval | It has landed at least one unit |
| Sorties | `22, 34 city cells destroyed` | Air | It has flown at least one |
| Hired | `Raised at Tunis, served 2 sides` | Mercenaries, and any unit that once was one | Always |
| Honors | `Turin, Milan, Genoa +2` | Infantry, armor, air | It has at least one |

A missile shows no Service section at all.

### The Rank Row

The row holds a rank word, then a middle dot, then the time served.

The rank word comes from the unit's fights under fire, which is a smaller number than the fights the Record row shows whenever the unit has fired without being at risk:

| Fights Under Fire | Rank Word |
|---|---|
| 0 or 1 | Green |
| 2 to 4 | Seasoned |
| 5 to 9 | Veteran |
| 10 or more | Old Guard |

The time served is the number of turns since the unit was formed, counting whole turns only, in the map's own unit of time:

- On the global map a turn is a month: `1 month`, `14 months`.
- On a regional map a turn is a week: `1 week`, `31 weeks`.

A unit formed this turn has served no whole turn, so its row is the rank word alone: `Green`. That is the whole Service section of a new unit (`service-new-unit.png`).

### The Benefit Row

The row names what the unit's rank gives it in this match, in the terms of What Rank Gives:

- `No weather losses` for a Veteran infantry or armor unit.
- `No weather losses, half-price repair` for an Old Guard infantry or armor unit.
- `Half-price repair` for an Old Guard naval or air unit.

The row is left out when the unit has no benefit. `No weather losses` is also left out in a match where the weather cannot take a step from any unit. In a match with step losses off there is no Benefit row at all.

### The Record Row

Up to three parts, joined by commas, each left out when it is zero:

- `N fights` (`1 fight`).
- `N kills` (`1 kill`).
- `N hits taken` (`1 hit taken`). This part is never shown in a match with step losses off, because a unit there cannot survive a hit.

### The Farthest Row

`N hexes from <place>` (`1 hex from <place>`), where N is the greatest distance from home the unit has ever stood at the end of a turn, and the place is the birth place the Origin line would name for a city, in the wording the client already uses for the unit's birth place. When the birth place has no name, the row reads `N hexes from home`.

This is a high-water mark. It never goes down when the unit comes back.

### The Drops, Sealift And Sorties Rows

- **Drops:** the number of air drops in which this infantry unit landed.
- **Sealift:** `N units landed` (`1 unit landed`), the number of land units this ship has carried and put ashore on a hex other than the one they boarded at.
- **Sorties:** the number of air strikes and air drops this air unit has flown. When its strikes have destroyed city cells, a comma and `N city cells destroyed` (`1 city cell destroyed`) follow.

### The Hired Row

- A mercenary raised in a hex: `Raised at <place>`, or `Raised` when the hex has no named place.
- A unit hired from Neutral: `Hired from Neutral`.
- When the unit has been owned by more than one seat, `, served N sides` follows. Neutral does not count as a side.

A unit that deserts to Neutral and is hired again keeps its whole record.

### The Honors Row

Honors are city names.

- **Infantry and armor** earn a city when the unit stands in that city's hex at the end of a turn in which its side takes control of the hex from another owner, Neutral included.
- **Air** earns a city when one of its strikes destroys at least one city cell in that city's hex.
- A hex with no named city earns nothing. Use the city names the map already draws.
- A unit earns each city once, however many times it is taken or struck.

The row lists the most recent three, newest first, joined by commas. When the unit has more, ` +N` follows, where N is the number not shown.

### Width

The Service section never makes the tip wider than its present maximum, which the control tooltips document gives as 320 pixels. The same holds for a tip whose other rows are short: the section does not stretch it past that limit to keep a row on one line.

- A row that would pass the limit wraps onto a second line inside the tip, and a third when it must.
- A row breaks only at a space. A row with commas breaks after a comma before it breaks anywhere else, so a count stays with its noun (`34 city cells destroyed`) and a city name of several words stays whole where the width allows.
- A continuation line starts at the tip's left padding, as the first line does.
- The ` +N` of the Honors row stays on the same line as the last city name.
- A single word wider than the tip, which no shipped city name is, is cut with an ellipsis and never widens the tip.

Honors, Sorties and Hired are the rows most likely to wrap.

## What Rank Gives

Both benefits exist only in a match with step losses on, because only there can a unit lose a step to the weather or be repaired. They apply to every owner's units alike, mercenaries and Neutral units included, and a unit keeps its rank when it changes owner.

### No Weather Losses

A **Veteran** or **Old Guard** infantry or armor unit never loses a step to the weather.

- In the owner's stack callout, the attrition mark is not shown for such a unit.
- The turn report never lists it among weather losses.
- Nothing else about weather changes for it. Its weather bonuses in combat are as its birth gives them.

### Half-Price Repair

An **Old Guard** unit of any type is repaired for half the usual price of a step, rounded up to a whole point.

- The Strength line of a damaged Old Guard unit shows the reduced price: `Strength: 1/2 (repair 23 points)` where another air unit of the same match shows 45.
- Where and when a unit can be repaired, and one step each turn, are unchanged.

### What Rank Does Not Give

Rank changes no attack, defense or anti-air roll, no casualty order, no movement, no sight, no cost to build or hire, and no upkeep. A missile has no rank and no benefit.

## What Counts

These definitions are the content of the record, so they are part of what the player sees.

- **A fight** is counted once for each turn in which the unit did at least one of these: fired or was fired on in ranged fire, took part in a melee, flew an air strike or an air drop, was in the target hex of an air strike on units, or had sub-units in a tactical battle. Several of these in one turn still count as one fight.
- **A fight under fire** is a fight in which the unit did at least one of these: was fired on in ranged fire, return fire included; took part in a melee; flew an air strike or an air drop against a hex that held a unit able to fire at it; was in the target hex of an air strike on units; or had sub-units in a tactical battle. Firing at range without being fired on is a fight, and is not a fight under fire. So is an air strike on a hex with no defender. At most one is counted each turn.
- **A kill** is counted for every unit on the hitting side of the ranged fire or melee in which an enemy unit was destroyed, and for the air unit whose strike destroyed it. So one destroyed enemy can add a kill to several units. A kill is counted only when the enemy unit is destroyed, not when it is damaged. Cargo lost with a destroyed carrier adds no kill. An enemy parent unit destroyed in a tactical battle adds a kill to every surviving parent on the other side of that battle.
- **A hit taken** is a hit in combat that removed a step and left the unit alive. A step lost to weather is not a hit taken.
- **Distance** is counted in strategic hexes, in a straight line, from the birth hex.

A record starts empty when a unit is formed, raised, or placed at the start of a match. A unit in a match saved before this feature starts with an empty record from the turn the match is loaded.

A record survives a save and a load, a change of owner, a ride on a ship or aircraft, and a tactical battle.

## Who Sees A Record

- **A player sees the Service section only on their own units.** An enemy or Neutral unit's tip ends after its Bonuses section, as today (`service-enemy-unit.png`). A record would say where the unit has been, which fog of war hides.
- **An observer sees every unit's Service section.**
- **After a match ends, everyone sees every unit's Service section.**
- The attrition mark on an enemy unit, wherever a player sees one today, does not depend on that unit's rank. It shows as it does today, so it cannot be used to read an enemy's rank.
- In a match with several people, a player never receives another seat's records while the match is running.

## Tactical Battles

A sub-unit's tip shows its parent unit's Service section, as it stood when the battle began. The record does not change during the beats of a battle. When the battle ends, the turn's fight, kills and hits are added as for any other fight.

## The Turn Report

When a player loses a unit, the line for that unit in the turn's loss report ends with a short farewell built from its record (`service-loss-report.png`). The line keeps the place in the report, the grouping by cause and the unit name it has today.

The form is:

`<unit name>, <rank word>: lost <at or over> <place> after <time served>, <first count> and <second count>.`

- **Place** is the named city of the hex where the unit was lost, or the hex's own label as the report already gives it when there is no city. An air unit lost on a strike or a drop is lost `over` the target. Every other loss is `at`.
- **Counts** are taken in this order, and the first two that are not zero are used: sorties (air only), fights, kills, units landed (naval only). With one count, `and` is dropped. With none, the sentence ends after the time served.
- A unit lost in the turn it was formed reads `lost at <place> in its first month`, or `in its first week` on a regional map.
- A missile's line does not change.

Examples:

- `1st Infantry, Old Guard: lost at Genoa after 31 months, 14 fights and 5 kills.`
- `1st Squadron, Veteran: lost over Milan after 14 months and 22 sorties.`
- `9th Infantry, Green: lost at Genoa in its first month.`

Only the player's own lost units get a farewell. The lines for enemy units lost stay as they are.

## Working With Other Elements

- The selection panel, the Forces tab and the map pieces show nothing new. The stack callout changes in one way: it leaves the attrition mark off the owner's Veteran and Old Guard infantry and armor. The record itself appears only in the unit tip and the turn report.
- Any place that shows a repair price shows the reduced price for an Old Guard unit.
- The Strength line and the cracks on a piece already show a unit's present damage. The record shows its past. `4 hits taken` beside `Strength: 1/2` is expected and correct, because repairs restore steps and do not erase history.
- Reduced motion, the map palette and the weather effects have no bearing on this feature.

## Documents To Update

- `doc/ux/stack-callout.md`, which specifies the Bonuses tip: the new section, its rows and who sees it.
- `doc/ux/selection-panel.md` and `doc/ux/hex-tooltips.md`, where they describe the same tip.
- `doc/ux/reports-tab.md` and `doc/ux/notifications-and-feedback.md`: the farewell line.
- `doc/how-to-play.md`: a short passage on reading a unit's record, including that kills are shared, how rank is earned and what it gives.
- `doc/combat-rules-v4.md`: the two benefits, in the sections on weather attrition and repair, and the definition of a fight under fire.
- `doc/ux/control-tooltips.md`: nothing in the attrition mark's sentence changes, but the document should say the mark is not shown for the owner's Veteran and Old Guard units.
- `doc/ai-commander-prompts/`: the rule, and the rank of the commander's own units where they are listed.
- `doc/README.md`: the rank thresholds and the repair discount in the engine constants table, if they become named constants.
- `doc/multiplayer-v1.md`: that a seat's records are sent only to that seat until the match ends.
- `doc/save-files.md`: that a match file keeps each unit's record.
- Known Deviations in each UX document touched, with the reason that the reference has no such feature.

## What Must Not Change

- Any rule of play other than the two benefits. Combat rolls, casualty order, movement, sight, costs and upkeep are as today.
- What an AI commander is told about enemy units. A commander learns the two benefits and the rank of its own units, as a human player does, and nothing about an enemy's record or rank. The rest of the record is not in a prompt, a briefing or a tool answer.
- The unit tip above the Service section, for every unit.
- The tip of an enemy or Neutral unit during a match.
- The loss report's grouping, order and the lines for enemy losses.
- A match with step losses off, apart from the Service section and the farewell line, which both still appear there without `hits taken` and without a Benefit row. Such a match resolves exactly as it does today.

## Acceptance Checks

1. A unit formed this turn shows `Service:` and one row, `Rank: Green`.
2. After one whole turn on the global map the row reads `Green · 1 month`, and on a regional map `Green · 1 week`.
3. A unit with 2, 5 and 10 fights under fire shows Seasoned, Veteran and Old Guard. A unit that fires at range for ten turns without being fired on shows `10 fights` and stays Green.
4. Two fights in the same turn raise the fight count by one.
5. Three units that together destroy one enemy unit in a melee each gain one kill. Damaging an enemy unit without destroying it adds no kill.
6. A unit that is hit and survives gains one hit taken. A unit that loses a step to weather does not.
7. In a match with step losses off, no Record row ever contains `hits taken`.
8. An infantry unit that marches 4 hexes out and 4 back shows `Farthest: 4 hexes from <its birth place>`.
9. A ship that carries two infantry units to another hex and lands them shows `Sealift: 2 units landed`. Loading and unloading in the same hex adds nothing.
10. An air unit shows a sortie for each strike and each drop, and the city cells its strikes destroyed.
11. An infantry unit in a hex with a named city, in the turn its side takes that hex, gains that city as an honor. Taking the same city again adds nothing.
12. A unit with five honors shows the newest three and `+2`.
13. A raised mercenary shows `Hired: Raised at <place>`. After it deserts and another seat hires it, the row ends `, served 2 sides`, and its other rows are unchanged.
14. A missile's tip has no Service section.
15. A player's tip for an enemy unit has no Service section during a match, and has one after the match ends.
16. An observer's tip has a Service section for every unit.
17. A joined player's client never receives another seat's record during a match.
18. A sub-unit's tip in a battle shows its parent's Service section, unchanged through the battle.
19. Saving and loading a match keeps every row of every record.
20. A match file from before this feature loads, and its units show `Rank: Green` with their true time served.
21. A lost unit's line in the turn report ends with its farewell, in the forms given above, and the report's grouping and order are as before.
22. No row in any Service section shows a zero.
23. A unit with three long honors and a long Hired row shows a tip no wider than the tip's maximum width, with those rows wrapped at a comma or a space.
24. A Veteran infantry unit and a Green one of the same birth end a turn in the same unsheltered hex in weather neither has a tag for, at High, on the global map. The Green unit loses a step. The Veteran does not, and its row in the owner's stack callout showed no attrition mark.
25. A Veteran air or naval unit has no Benefit row.
26. A damaged Old Guard unit's Strength line shows half the usual repair price, rounded up, and that is the amount its repair takes from the hex's production.
27. A Seasoned unit is repaired at the full price and can lose a step to the weather.
28. A player's view of an enemy stack is the same whether the enemy units are Green or Old Guard.
29. An AI commander's briefing names the rank of its own units and no enemy's.
30. A unit hired away from another side keeps its rank and its benefits.
31. With step losses off, a match resolves to the same state with this feature as without it, given the same seed and orders, and no unit shows a Benefit row.

## Assumptions To Confirm

The owner asked for a brief, evocative history that can vary by unit type, and agreed the two rank benefits. These points are the planner's reading and can be changed without disturbing the rest:

1. The heading is **Service**, not History.
2. The rank words and their thresholds: Green, Seasoned, Veteran, Old Guard at 0, 2, 5 and 10 fights under fire.
3. Kills are shared by every unit on the hitting side, as the engine already credits them. The tip says `kills` without a qualifier, and the play guide explains it.
4. "Battles won" is left out. A win is hard to define fairly for ranged fire and for fights with three sides, and a fight count with kills tells the story without it.
5. Total distance traveled is left out in favor of the farthest point from home, which cannot be inflated by shuttling between two hexes.
6. Players do not see enemy records until the match ends.
7. Time served for a unit from an older match file is its true age, while its counts start at zero.
8. Naval units earn no honors.
9. The farewell line is for the player's own units only.
10. The benefits are not a match option. They apply in every match with step losses on, including one saved before this feature, where every unit starts Green.
11. Half a repair price rounds up to a whole point.
12. The Record row keeps the wider count of fights while rank uses fights under fire. The simpler alternative is one count, fights under fire, for both.
13. The benefits are untested numbers. Play should show whether Veteran at 5 is reached often enough to matter.

## Value Reference

| Value | Setting |
|---|---|
| Section heading | `Service:` |
| Row order | Rank, Benefit, Record, Farthest, Drops, Sealift, Sorties, Hired, Honors |
| Rank thresholds, in fights under fire | Green 0, Seasoned 2, Veteran 5, Old Guard 10 |
| No weather losses | Veteran and Old Guard, infantry and armor |
| Half-price repair | Old Guard, every type with a rank, rounded up |
| Time unit | Months on the global map, weeks on a regional map |
| Honors shown | Newest 3, then `+N` |
| Farewell counts used | First 2 that are not zero, of sorties, fights, kills, units landed |
| Types with no section | Missile |
