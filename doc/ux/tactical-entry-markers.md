# Tactical Entry Markers

The magnifier buttons on contested hexes that start a battle during planning.

## Purpose

Let a player start a battle on a contested hex before pressing Ready, as the reference's tactical entry buttons do. It follows `tacticalEntryLayer.ts` of the reference.

## Availability

A marker shows on a hex when every condition holds: the match is in its planning phase, battles with humans are on in the match, the player has not fought a battle this turn, the hex is known to the player, exactly two owners have units there with the player among them, and the other one is not human unless the match allows every battle. There are none while observing, in a replay, during a playback or in a battle. They show from the zoom at which the build markers show ([build-popup.md](build-popup.md)).

They do not depend on "Offer tactical battles": the markers show with the tick off too, and a battle can still be started from one, as in the reference.

## Information Displayed

A small magnifier button in the lower band of the hex, in the shared button colors, like the build markers. Its tip is "Click to start or resume the battle in this hex. That also stops world-map playback, and the click does nothing while you are aiming an order." ([control-tooltips.md](control-tooltips.md)).

## Inputs and Responses

### Mouse

- A click sends the request to start a battle there. It selects no unit, and it closes the build popup. The button takes clicks up to 6 pixels outside its edge, as in the reference, because a near miss would select a unit and the marker does nothing while one is selected.
- It does nothing while an order is previewed: units are selected, and Shift is not held. Aiming is one case of that.
- While a start request is open, further clicks do nothing. A refusal, which shows the host's text as a toast, or the battle's arrival ends that state.
- When the seat is Ready the host refuses with a text, which shows as a toast.

### Keyboard

None.

### Other

The host withdraws every AI commitment while a battle that a player started in planning is fought. The battle opens at once, with no turn playing first.

## States

- Hidden: any condition above fails.
- Shown: all hold.

## Invariants

- The client's rule is a copy of the host's entry check. The host validates every request.
- A hex with a marker is known to the player and has exactly two owners.

## Strategic and Tactical Differences

The markers belong to the strategic map and are hidden in a battle.

## Several Humans

A hex between two humans has a marker only when the match allows every battle. One human plays on each client.

## Related Documents

- [tactical-battles-list.md](tactical-battles-list.md)
- [tactical-battle-controls.md](tactical-battle-controls.md)
- [build-popup.md](build-popup.md)
- [modes-and-transitions.md](modes-and-transitions.md)

## Known Deviations

- **The glyph is an icon of the port's own.** The reference uses an emoji, which the client's fonts may lack.
- **A selection with no Shift stands for an order preview.** The reference ignores the click while the pointer shows a route or a target.
- **Markers are hidden while a turn plays.** The map then still shows the old board. The reference keeps them, and a click stops the playback. It hides them only while dice chips show.
- **One battle a turn.** The markers go away for the rest of the turn once the player has fought a battle in it. A battle from the Tactical Battles list counts for the turn that it opens in. The reference lets the player start one again, and the host here refuses it.
- **"Resume" in the tip has no counterpart.** The tip keeps the reference's sentence, but a battle that was left cannot be resumed here.

## Open Questions

None.

## Code Entry Points

`BattleMarkers` in `AgentWars.Presentation/Battles/Entry`, and `BattleMarkerLayer`, `BattleMarkerButton` and `BattleEntry` in `AgentWars.Godot/Battles`.
