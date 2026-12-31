# Fixes to Build With Build-Feature

The owner builds these items in one build-feature run, in the order listed. Give the skill a branch name and the capability "The items in the list." Each item has a capability, the reason for it and notes for the plan. Items are added as they come up.

## Open the Stack Callout on a Hex With One Friendly Unit and Enemy Units

**Capability:** A click on a hex that holds one or more of the player's units and one or more enemy units opens the stack callout, as a click on any other mixed or crowded stack does. Only a hex that holds a single unit of any owner starts move planning with a click.

**Why:** The owner clicked a hex with one friendly unit and enemy units and got move planning, with no way to see the enemy units from the callout.

**Notes for the plan:**

- The port decides in `MapGesture.Click` (`AgentWars.Presentation/Selection/MapGesture.cs`): `bool sole = click.SelectableInHex == 1` counts only the selectable units, so one friendly unit among enemy units sole-selects it (`ClickAction.SelectSoleUnit`). `MapInput` (`AgentWars.Godot/Play/MapInput.cs`, about line 552) acts on it.
- The reference, at `v3.10.3`, sole-selects only when the hex holds one unit of any owner: `!e.shiftKey && unitsAtHit.length === 1 && soleSelectableUnitId` in `src/renderer/map/mainMapInteractions.ts` (about line 852). With a lone human unit among others (`loneHumanUnit`), it selects that unit and also schedules the callout (`scheduleDeferredStackCallout`), unless hover planning is on. So this fix brings the port back to the reference, and is not a deviation.
- Decide from the reference whether the lone friendly unit is also selected when the callout opens, and keep that. Keep the Shift toggle, the 250 ms delay, the double-click path, and the rule that a click during hover planning opens no callout.
- Check the same rule on a battle's map, and on a hex with the player's unit and a Neutral or allied unit.
- Update `doc/ux/` where the click rules are written (search for "one selectable unit" and `SelectSoleUnit`), and the tests of `MapGesture.Click`.

## Show a Damage Mark After Each Unit's Name in the Stack Callout

**Capability:** With step losses on, each unit row of the stack callout shows a damage mark right after the unit's name and before the other icons (the tech and weather marks): two red crosses for a unit that has lost two or more steps, one red cross for one step lost, and a green check mark for a unit with no damage. With step losses off, rows look as they do now.

**Why:** The owner wants a unit's damage to read at a glance in the callout, in the visual language of the reference's status icons.

**Notes for the plan:**

- The marks are the reference's own status pictures, at `v3.10.3`: `static/status/x_mark_double.svg` (two steps or more lost), `static/status/x_mark.svg` (one step lost). Copy them into `AgentWars.Godot/Assets/Icons/` as the other status icons were. `x_mark.svg` is already there (`TipIcon.Blocked` in `AgentWars.Presentation/Tooltips/TipIcons.cs`); `x_mark_double.svg` is not.
- The reference has no check mark. Draw a new `check_mark.svg` in the style of `static/status/arrow_up.svg`: a 24 by 24 view box, fill `#2EAD4B`, stroke `#1B6E2E`, stroke width 1.2, round joins, and a weight that matches the arrow. Record it under Known Deviations as the port's own icon, since the reference has no damage marks.
- Infantry and air take two hits, so only armor and naval units (three hits) can show two crosses. Missiles take one hit and always show the check.
- The callout's model is `StackCalloutModel` (`AgentWars.Presentation/Panels/StackCalloutModel.cs`), whose `WithStrength` now appends " 2/3" to the row text of a damaged unit (`StrengthText.After` in `AgentWars.Presentation/Board/StrengthText.cs`). Give the row a damage mark of its own, as data, and let the Godot callout draw it. The owner chose to drop that text from the callout once the mark shows: a row reads only the name and the mark. Remove `StrengthText.After` if nothing else uses it. The unit tip and the Forces tab keep the numbers.
- The callout shows every row the seat can see, enemy units included; show the mark on each row whose strength the seat may see, as `WithStrength` does now.
- Size the mark to the row's other icons, and keep the row's height. Update `doc/ux/` for the stack callout, its Known Deviations, and the `doc_shots` picture of the callout.

## Show the Damage Mark After the Strength in the Unit Tip

**Capability:** With step losses on, the unit tip's "Strength:" line ends with the same damage mark as the callout, after the numbers, such as "Strength: 2/3" and one red cross.

**Why:** The owner wants the tip and the callout to say a unit's damage the same way.

**Notes for the plan:**

- The line is built in `UnitBonusTips.StrengthOf` (`AgentWars.Presentation/Tooltips/UnitBonusTips.cs`, about line 107) and carried as `UnitIdentity.Strength` (`AgentWars.Presentation/Tooltips/UnitIdentity.cs`) into `BonusesTip.Describe`. For a damaged own unit it reads "2/3 (repair N points)": the owner chose to put the mark right after the numbers, before the repair price: "Strength: 2/3", the mark, then "(repair N points)".
- The tip already draws status icons inline (`TipIcon` and `TipIcons.AssetOf`); add the double cross and the check there, and share one rule with the callout for which mark a unit gets, so the two never disagree.
- Update `doc/ux/` for the unit tip and the `doc_shots` pictures that show the Strength line.
