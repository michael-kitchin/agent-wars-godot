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
| Ready | A check mark and "Ready" | "{ready} of {humans} ready" when the match has more than one human, otherwise none | Send the drafts and mark this seat ready |
| A commander is planning | "AI: {m:ss} (x{n})" with no check mark, where n counts the commanders still planning | none | Nothing. The button is disabled |
| Un-ready | "Un-ready" | "Waiting on {n}", where n counts every seat still in the match that isn't ready, or "AI: {m:ss} (x{n})" when only AI seats are left | Take Ready back. The drafts stay |
| Resolving and Playback | A check mark and "Ready" | none | Nothing. The button is disabled |

Counts leave out seats that the view lists as knocked out. The seconds count once a second, not each frame.

While observing, the button reads "Ready" as well, or "AI: {m:ss} (x{n})" while a commander is planning. It is enabled when every commander still in the match is ready and playback is over. Pressing it asks the host to resolve the turn. The checkbox "Start the next turn when every commander is ready", above the button, does the same by itself when it is ticked.

### Aim Buttons

The aim button, the target-type list of a strike and the air-drop button are in the selection panel. Their states and reasons are in [selection-model.md](selection-model.md). The target types are Enemy Units, Production, Airports and Seaports. The aim button shows a target reticle and no text, and the air-drop button shows its own icon. Their names are "Ranged attack", "Air strike", "Missile launch" and "Air drop". The pressed button takes the attack crimson.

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

Strategic only.

## Several Humans

"{ready} of {humans} ready" counts the human seats that pressed Ready. "Waiting on {n}" counts every seat still in the match that isn't ready, human or AI. The Ready of another seat is never shown as a draft, only as a count.

## Related Documents

- [modes-and-transitions.md](modes-and-transitions.md)
- [order-lifecycle.md](order-lifecycle.md)
- [console.md](console.md)
- [selection-panel.md](selection-panel.md)

## Known Deviations

- The client still reads "Resolving", "Playback" with the turn number, and "Next turn" while observing, shows no check mark, and has Ready in the top bar. The aim buttons still show words. The labels, the place and the icons above replace these in G4.1, where the interface is compared with the reference.
- Un-ready and the two counts are not in the reference. They exist because several humans can be in one match, and each may take Ready back until the turn resolves.
- The scripted commanders answer within milliseconds, so the Un-ready and AI wait states are rare until the model commanders arrive.
- The Stop button and the deferred consultation after playback come with the hybrid AI.

## Open Questions

None.

## Code Entry Points

`ReadyState` in `AgentWars.Presentation/Panels`, `ReadyButton` in `AgentWars.Godot/Chrome`.
