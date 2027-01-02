# Resolution Playback

The animation of a turn after it resolves, from this seat's view.

## Purpose

Show the movement and combat that just resolved, as far as this seat may know them.

## Availability

Runs after a turn resolves, when this seat's playback has something to show. It ends when its last stage and the fading of its dice chips end. A turn in which nothing happens goes straight to planning. Knocked-out and result screens wait for it.

## Information Displayed

The playback is built from the host's playback message for this seat, the board of the turn before and the board of the new view.

### Stages

In this order, skipping any stage with nothing to show:

1. Sight lines, in a replay of an Electron recording or of a match seen from every side ([replay-panel.md](replay-panel.md)), and for an observer of a live match while Fog of war and Sight cues are on. An observer who views as one seat sees that seat's lines only. With reduced motion on ([settings.md](settings.md)) the lines are not drawn in: they show fully drawn with their rings during the hold and not at all outside it, as the reference does, and the stage keeps its length.
2. Air units fly out on the dashed crimson arrow, and missile launches fly with them on a dotted crimson line. Both rise in an arc, and the flying piece follows it (`FlightArc`), as do the units' pieces on their way home. A flying piece's stalk runs to the ground below it, where its shadow moves with it. Then come air combat and air casualties, and last the air units return on a movement line in their seat's color.
   - **A missile's own piece** flies with its line, stands on the target until the strike's losses have shown, and is then gone. Its target is marked in air combat like a strike's, and the infrastructure and based air lost to it are part of that strike and stand until the air casualties end. A launch whose start is not known has no flight and begins with its mark.
   - **An air drop** plays here. The air unit flies to the target, and back when it survives, and each infantry unit it carried lands on the target. Each defender there that can fire at air rolls a die against it, shown as an AA row, until the air unit is destroyed with its infantry. With step losses off one hit destroys it, and with them on it can be hit and still land the drop ([../combat-rules-v4.md](../combat-rules-v4.md), §4.1).
   - **Units aboard** are not drawn while their air unit is away, also on a strike.
3. Ranged combat draws the solid crimson arrow for ground fire and the dashed one for the return fire of air units, then ranged casualties.
   - The ranged combat stage lasts only with ranged fire, and the ranged casualty stage only with a ranged loss. A turn with melee or an air loss alone has neither, and is 1.5 or 3 seconds shorter than the reference's (Known Deviations).
4. Movement: every resolved march and ferry of every side glides along its path, and so does a unit that goes ashore by its move. This seat's cargo travels inside its carrier, so only the carrier glides, also when the cargo boarded this turn. The same holds for every side's cargo when an observer watches every side. Another side's cargo glides on the same path as its carrier, because this seat is not told who is aboard.
5. Melee combat, then melee casualties. In a replay, melee combat also marks the hexes that a person lost without a fight. A loss after the last combat step, such as an air unit that lost its base, is shown with melee.

A loss shows on the hex where the unit was destroyed, on the world map and on a battle's map. An air unit shot down on its flight gets its mark and its wreck on the hex it flew to, not on the one it took off from, and so does what it carried. One destroyed by return fire where it stands keeps its own hex.

Each stage lasts 1,500 ms. Units appear, change and go at these times:

- A unit that moves stands on its start hex until the movement stage.
- A unit that is lost stays until the end of its stage's casualty time and is not drawn again, including on a flight home.
- A unit that was built or hired this turn appears after the last stage. An own unit that is gone without a loss, such as a deserter, goes then too. A unit whose owner changed keeps its old color until then.
- Boarding has no stage of its own. A unit that boarded without traveling is listed as aboard from the end of the movement stage.
- Infantry that was dropped and then moved on lands first, and glides from the drop's target in the movement stage.
- A loaded Neutral ship that the rules remove, because it has no landing to sail to, is not a loss. It goes as a unit that went out of sight does, and for an observer of every side after the last stage.

### Dice Chips

A chip shows every die rolled in one combat phase of one hex. It appears with its phase and stays for twice the time from the combat mark through its casualties, and it can outlast later stages. Chips follow their hex on the screen and are pulled back inside the map near the edges.

A chip hangs 6 px below the near edge of the underside of the piece it belongs to, which hovers on its stalk: ranged and return fire under the stack that fired, air strikes, anti-air and infrastructure counter-fire under the struck hex, and melee under the contested hex. Its face is `#1b2838` at 92%, its border `#5a7090`, and its text 10 px and bold.

- Each row shows a tag, then the roller's token, then the faces, then the hit number. The tags are ATK, DEF, RET (return fire) and AA (anti-air and infrastructure counter-fire). The hit number reads `≤N`. A face at or below it is a hit, drawn in `#86efac`, and a miss is `#8aa0b8`.
- The token is a small disk in the roller's map color with a white type symbol and a ring in its text color. The symbol is mirrored by the same rule as a piece's (see [map-surface.md](map-surface.md)). Infrastructure reads City, Airport or Port instead.
- Attack rows come first, then return fire, melee defense and anti-air. Within a kind, rows follow seat order with this seat first and Neutral last. Within a side: infantry, armor, naval, air.
- Rolls of the same kind, owner, unit type and hit number share a row. A row of more than three rolls shows a tally such as `2/5 ≤3`, hits first.
- A chip shows at most four lines. With more rows it shows three and a line `+N more`.

### What an Unseen Part Shows

| Part | What this seat sees |
|---|---|
| Enemy move, both ends in sight | The whole move |
| Enemy move, one end in sight | The unit appears from the fog, or fades into it, at that hex. It does not glide, so nothing hints at a direction |
| Enemy move, neither end in sight | Nothing |
| Enemy unit that goes ashore from a ship in a hidden hex | The unit appears at its end. The ship's hex is not told |
| Cargo of another side | A unit like any other. Nothing says that it is aboard |
| Enemy fire from a hidden hex | Only the effect on the target hex. The host does not say who fired, or how many. A hex that was out of sight when the shot was fired counts as hidden, even if it is in sight after the turn |
| Enemy air strike from a hidden hex | Only the effect on the target hex |
| Enemy launch | Only the impact. The origin of a foreign missile is never told |
| Another side's unit that came into or went out of sight without a move or a loss | It switches when movement ends |

A shot or flight with no known origin draws no line and marks only its target hex. A row that names a unit or hex that neither board holds is skipped, never an error.

## Inputs and Responses

- Playback has no controls. It cannot be skipped or paused. In a replay, the replay panel's Pause stops after the step that runs.
- Map gestures that change orders or the selection are ignored. Pan, zoom, right-click and the selection panel's close control still work.
- The Ready button reads "Ready" and is disabled, as in the reference. No order can be given.
- Updates that arrive during playback wait in order. A waiting view that the next one replaces, of the same turn, viewer and phase with nothing to play, mark or finish, is not shown, so many edits redraw the screen once. When the view that arrives is for a different viewer than the board on the screen, such as after a watched seat's knockout, the new view shows at once without playback.
- During Observe, the playback is that of every side, or of the seat being viewed.

## States

- Idle: no animation.
- Playing: a stage is on screen, or chips are still fading.
- Finished: the animation is cleared and the new view is shown.

## Invariants

- A playback never starts when it has nothing to show.
- Until the movement stage, every unit that moves is drawn on its start hex, except an air unit that its flight draws and the units aboard it.
- A message never holds a hex or a unit that this seat could not see, and never says who is aboard another side's carrier. The client draws everything it was sent and invents nothing.
- Dice chips never take input and never cover a click.
- A map gesture during playback never queues, changes or cancels an order.
- Orders of units that arrived this turn stay drawn until movement ends.

## Strategic and Tactical Differences

A beat of a battle, watched or fought, plays through the same script and stages, on the battle's own map, with sub-units in place of units (Known Deviations, below). The turn's toast and Reports entry wait until the battle closes ([modes-and-transitions.md](modes-and-transitions.md), Battle). For every viewer, the beat's report is filed and toasted when its playback starts ([reports-tab.md](reports-tab.md)). With step losses on, it also names the sub-units that were hit and still stand, so a beat that destroyed nothing can have a report. For a player who fights, the result of the battle waits until the last beat has played. The replay of a battle's beats plays each beat through the same script ([replay-panel.md](replay-panel.md)).

## Several Humans

Each client plays only its own seat's playback, and nobody waits for another client's animation. The host builds one playback per seat from what that seat could see before and after the turn.

## Related Documents

- [modes-and-transitions.md](modes-and-transitions.md)
- [replay-panel.md](replay-panel.md)
- [notifications-and-feedback.md](notifications-and-feedback.md)
- [map-overlays.md](map-overlays.md)
- [../multiplayer-v1.md](../multiplayer-v1.md)

## Known Deviations

- **A battle's air unit shot down on its flight is marked on its target.** The reference places it, with its casualty mark, on the hex of its base (`resolutionCasualtyDraw.ts`). The port shows the loss where it happened, as the strategic map does, by the owner's request of December 25, 2026.
- **Sight lines** look the same in a live match and in a replay. How they differ from the reference's is in [replay-panel.md](replay-panel.md), Readability on the Tilted, Lit Map.
- **The ranged stages show only ranged fire and ranged losses.** The reference marks the ranged lightning with `rangedCombatHexes ?? combatHexes` and the ranged casualties with `rangedCasualtyHexes ?? casualtyHexes`, so a turn with melee but no ranged fire, or with an air or melee loss but no ranged loss, plays an empty ranged stage that marks the other fight early and adds 1.5 s. The port leaves that out, in a live match and in a replay of an Electron recording, so such a turn is 1.5 or 3 seconds shorter. In the two recordings it happens on six turns (turns 3, 4 and 6 of fog-off and 3, 4 and 5 of fog-on), all in the casualty stage ([../combat-rules-v4.md](../combat-rules-v4.md), Reference Bugs Fixed in the Port, item 8).
- **Hexes lost without a fight** are marked in the melee combat stage (`controlLossLightningHexes`) as in the reference, but the host names them for each seat, and an observer of every side gets the union over sides, where the reference had one human. A hex goes to the list only when its new controller is named and the seat has no unit on it at the end of the turn.
- **The turn-update toast** and the Reports tab entry show when the playback of the turn ends, and the turn is reported once ([reports-tab.md](reports-tab.md)). The Updates section ends with Electron's sentence about fights the seat did not see: "Unknown battle observed in Africa, Europe.", or "Unknown battle observed in an unidentified continent." when a fight's hex has no continent. The host works out the continents (`TurnPlayback.UnseenBattles`) and sends only their sorted names, never a hex, a side or a count, and nothing with fog off. The client words the sentence (`UnknownBattleSentence`).
- **A lost piece plays on.** The reference removes a lost unit's marker when the stage's casualty time ends. Here the piece stays through that time as the reference's does and then plays for 0.7 s as a separate piece without stalk or shadow: a white flash for the first 0.12 s, then it shrinks to 0.15 of its size and sinks 1.6 units while it fades out, with a burst of 18 sparks. A pile's count still drops at the reference's moment. The playback runs up to 0.7 s longer when the last loss falls at its end. A fight that no one sees is left out, as is a unit that rode a lost carrier. The lit raised map has no flat marker to wipe, and a piece that vanishes at once is easy to miss at the farther views. `effects-off=lostcoins` restores the instant removal.
- **A beat of a tactical battle** plays through the same script as a turn: `BeatScript` turns a beat into a `TurnPlayback`, and sub-units stand in for units through `TacticalLossIds`. The battle scene draws it, and the beat plays when it arrives, before the next beat's orders.
- **A ranged or air combat cell with neither a shot nor a die** gets no mark in a battle beat. The marks of a playback belong to the melee stage, and changing that would change how strategic turns play.
- **A unit that leaves sight** during playback is covered by tests of the timeline. Nobody has watched one on the screen yet.

## Open Questions

None.

## Code Entry Points

`PlaybackScript`, `PlaybackPhase`, `DiceChips` and `HeldOrders` in `AgentWars.Presentation/Playback`, `TurnPlaybacks` in `AgentWars.Core/Turns`. `PlaybackRunner` in `AgentWars.Godot/Play` queues the views and plays each turn, `PlaybackLayer` and `UnitLayer` in `AgentWars.Godot/Terrain` draw it, `DiceChipLayer` in `AgentWars.Godot/Chrome` draws the chips, and `MoverGroups` in `AgentWars.Presentation/Playback` joins movers that share a path. In the same folder, `MissileFlights` finds the missile of each launch, and `CoinOrder` keeps each pile on the coin that drew it last. `TurnAnimation` in `AgentWars.Godot/Play` runs one turn's script for live matches and replays.
