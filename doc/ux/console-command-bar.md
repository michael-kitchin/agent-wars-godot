# Console Command Bar

The Ready button in the console footer, and the aim buttons that go with it.

## Purpose

Give the player the controls that end the turn or start a targeted order.

## Availability

Ready shows whenever the console does, folded or open. The aim buttons show in the selection panel while units are selected. Both follow the states below.

## Information Displayed

### Ready

One button across the width of the footer, under the commander status line. It has four states, from board 7 of the mockups:

| State | Label | Second line | Pressed means |
|---|---|---|---|
| Ready | A check mark and "Ready" | "{ready} of {humans} ready" when the match has more than one human, otherwise none | Send the drafts and mark this seat ready |
| Un-ready | "Un-ready" | "Waiting on {n}", where n counts every seat still in the match that isn't ready, or "AI: {m:ss} (x{n})" when only AI seats are left | Take Ready back. The drafts stay |
| Resolving | "Resolving" | none | Nothing. The button is disabled |
| Playback | "Playback" | "Turn N", the resolved turn | Nothing. The button is disabled |

Counts leave out seats that the view lists as knocked out. The seconds count once a second, not each frame.

While observing, the button reads "Next turn". It is enabled when every commander still in the match is ready and playback is over. Pressing it asks the host to resolve the turn. The checkbox "Start the next turn when every commander is ready", above the button, does the same by itself when it is ticked.

### Aim Buttons

The aim button, the target-type list of a strike and the air-drop button are in the selection panel. Their states and reasons are in [selection-model.md](selection-model.md). The target types are Enemy Units, Production, Airports and Seaports. The pressed button takes the attack crimson.

## Inputs and Responses

- Ready sends the drafts of this turn as one set and marks the seat ready. The host answers with a refusal or with the next state.
- Un-ready takes it back. While this seat is ready, nothing can be edited, because the host refuses it.
- A refusal shows its reason on the map toast and returns the button to Ready.
- Pressing a disabled button does nothing.

## States

Ready enabled, Un-ready, Resolving, Playback, Next turn enabled, Next turn disabled, and the aim states in the selection panel.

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

- The scripted commanders answer within milliseconds, so the Un-ready and AI wait states are rare until the model commanders arrive.
- The Stop button and the deferred consultation after playback come with the hybrid AI.

## Open Questions

None.

## Code Entry Points

Filled in when the code is built: `ReadyState` in `AgentWars.Presentation/Panels`, `ReadyButton` in `AgentWars.Godot/Chrome`.
