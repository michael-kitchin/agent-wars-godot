# Console Command Bar

The Ready button in the console footer, and the aim buttons that go with it.

## Purpose

Give the player the controls that end the turn or start a targeted order.

## Availability

Ready shows whenever the console does, folded or open. The aim buttons show in the selection panel while units are selected. Both follow the states below.

## Information Displayed

### Ready

One button across the width of the footer, 46 px high, under the commander status line. Its labels are the reference's. Only Un-ready and the counts of humans are new, for a match with several humans:

| State | Label | Second line | Pressed means |
|---|---|---|---|
| Ready | A check mark and "Ready" | "{ready} of {humans} ready" under the word, in smaller muted type, when more than one person is present in the match, otherwise none. The check, the word and the line are centered on each other, and the button is 46 px high | Send the drafts and mark this seat ready |
| A commander is planning | "AI: {m:ss} (x{n})" with no check mark, where m:ss is the longest current planning time of the commanders that are planning, as the host counts it, with one digit for the minutes under ten minutes, where the reference shows two, and n counts only those commanders, stand-ins included | none | Nothing. The button is disabled |
| Un-ready | "Un-ready" | "Waiting on {n}", where n counts every seat still in the match that isn't ready, or "AI: {m:ss} (x{n})" when only seats that plan themselves are left and a commander is planning | Take Ready back. The drafts stay |
| Resolving and Playback | A check mark and "Ready" | none | Nothing. The button is disabled |

Counts leave out seats that the view lists as knocked out. The seconds count once a second, not each frame, and only the button's label is redrawn when they change. When every seat in the match is ready and the turn has not yet played back, the button reads Resolving, which is "Ready" and disabled, and never "Un-ready".

While observing, the button reads "Ready" as well, or "AI: {m:ss} (x{n})" while a commander is planning, the same planning time that a player sees. It is enabled when every commander still in the match is ready and playback is over. Pressing it asks the host to resolve the turn.

The checkbox "Start the next turn when every commander is ready", above the button, does the same by itself when it is ticked.

### Ready in a Battle

While a battle is on screen ([tactical-battle-controls.md](tactical-battle-controls.md)), the same button readies the next beat instead of the next turn:

| State | Label | Pressed means |
|---|---|---|
| Planning, with no party planning | A check mark and "Ready" | Ask the host to resolve the beat on screen. A player who fights sends the orders drafted for the beat with it |
| A party's commander card shows that it plans, or Ready was pressed for this beat | "AI: {m:ss} (x{n})", where n counts the planning parties | Nothing. The button is disabled |
| The battle opens, a beat plays back, the result shows, or this client plays a seat that is not a party of the battle, which happens only after a load | A check mark and "Ready" | Nothing. The button is disabled |

A player cannot take the Ready of a beat back, as in the reference. After the player's press the button reads "Ready", disabled, as soon as no commander plans any more. When the rules refuse one of the drafted marches, a toast gives the reason and nothing is sent.

The checkbox shows only to an observer. Ticked, it presses Ready once for each beat of each battle, without waiting for the commander cards, because the host waits for the commanders after the press. The turn's own automatic press stays quiet while a battle is on screen, and starts the first turn after it. A refusal returns the button to Ready only when the host says that the battle is over, the beat is stale or the request is invalid. Other refusals, such as one of a message, say nothing of the beat and leave the button as it is.

### Aim Buttons

The aim button, the target-type list of a strike and the air-drop button are in the selection panel. Their states and reasons are in [selection-model.md](selection-model.md).

The target types are Enemy Units, Production, Airports and Seaports. The aim button shows a target reticle and no text, and the air-drop button shows its own icon. Their names are "Ranged attack", "Air strike", "Missile launch" and "Air drop". The pressed button takes the attack crimson.

## Inputs and Responses

- Ready sends the drafts of this turn as one set and marks the seat ready. The host answers with a refusal or with the next state.
- Un-ready takes it back. While this seat is ready, nothing can be edited, because the host refuses it.
- A refusal shows its reason on the map toast and returns the button to Ready.
- Pressing a disabled button does nothing.

## States

Ready enabled, Ready disabled, waiting on commanders, Un-ready, and the aim states in the selection panel.

## Invariants

- Ready never ends the turn while the match is over, while a Ready request is in flight, or while playback runs.
- The button's label and second line come only from the view and the seat statuses, never from a guess.
- A failed Ready leaves the drafts in place.

## Strategic and Tactical Differences

On the world map Ready ends the turn. In a battle it readies the next beat, as above. The aim buttons show for a player's selection and not for an observer.

## Several Humans

"{ready} of {humans} ready" counts the human seats that pressed Ready, out of those whose player is present. A person who is away and an empty seat do not count. "Waiting on {n}" counts every seat still in the match that isn't ready, human or AI. The Ready of another seat is never shown as a draft, only as a count.

## Related Documents

- [modes-and-transitions.md](modes-and-transitions.md)
- [order-lifecycle.md](order-lifecycle.md)
- [console.md](console.md)
- [selection-panel.md](selection-panel.md)

## Known Deviations

- **The planning clock shows one digit of minutes,** "AI: 0:08 (x1)" where the reference shows "AI: 00:08 (x1)". It saves room on the button, the user's decision. A wait of ten minutes or more shows two digits.
- **Un-ready and the two counts** are new. Several humans can be in one match, and each may take Ready back until the turn resolves.
- **Start and Stop are not in the footer.** As in the reference, they are only on the Commanders tab ([opponent-tab-commander.md](opponent-tab-commander.md)). Ready reads "AI: {m:ss} (x{n})" and waits for the commanders only as [modes-and-transitions.md](modes-and-transitions.md) says.
- **The consultation is not deferred.** The reference starts the commanders' planning after the player's playback. The host here starts it at once, so Ready can show "AI: {m:ss} (x{n})" with a clock that counted from the true start ([opponent-tab-commander.md](opponent-tab-commander.md)).

## Open Questions

None.

## Code Entry Points

`ReadyState` in `AgentWars.Presentation/Panels`, `BattleReady` and `BattleAutoAdvance` in `AgentWars.Presentation/Battles`, `ReadyButton` in `AgentWars.Godot/Chrome` and `ReadyControl` in `AgentWars.Godot/Play`.
