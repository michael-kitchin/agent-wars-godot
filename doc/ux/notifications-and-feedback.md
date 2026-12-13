# Notifications and Feedback

Every way the client tells the player something.

## Purpose

List the feedback channels, say which exist, and say what each is used for, so a message is not shown in two places or none.

## Availability

The map toast exists from G4.1. The other channels come later.

## Information Displayed

### Channels

| Channel | Used for | Lifetime | Exists after G4.1 |
|---|---|---|---|
| Map toast | Refused orders and errors. Later, turn-loss summaries | Until dismissed, or 24 seconds (the reference's `TOAST_DURATION_MS`). A new toast replaces the old one and restarts the time | Yes, for errors |
| Reports tab | A copy of every informational toast and one entry per commander dispatch | The match | No. The Reports tab comes with the console and panels work |
| Commander message toast | A commander's messages and strategy, one tab per seat | Until dismissed | No |
| Banner | Connection and waiting events of a match with several humans | While the condition lasts | No |
| Hex tooltip | The hex readout | While the pointer rests | No |
| Control tip | Why a control exists and what it takes | While the pointer rests | No |
| Bonuses tooltip | A unit's birth bonuses | While the pointer rests | No |
| Stack callout | The units in a hex | Until closed | Yes. See [stack-callout.md](stack-callout.md) |
| Chimes | One when Ready becomes usable and two at the end of a match | Instant | No |

### The Map Toast

A band at the top of the map, 12 px below its top edge and 12 px in from the right edge of the visible map. It uses the panel color of [../ui-style-guide.md](../ui-style-guide.md). An error has a light-red border and the error text color. The body is the message text and has a dismiss control. It never grows wider than a third of the visible map.

The text of a refused order is the reason that the core's rules or the host gave, in one sentence. A refusal from the host reads the same as a refusal from the client's own check.

## Inputs and Responses

### Mouse

- A click on the dismiss control hides the toast and cancels its timer.
- A click on the toast stays on the toast. The wheel still zooms the map.

### Keyboard

None.

### Other

- A new toast replaces the previous one.
- A `RequestRefused` update from the host shows its text as an error toast.
- The host's closing of the connection shows one error sentence and returns to the lobby.

## States

- Hidden: the start state, and the state after dismiss or after the time ends.
- Visible: a message is showing. A newer message replaces its body and restarts the time.

## Invariants

- Errors show on the map toast only.
- A toast always hides after its time unless a newer one replaced it.
- A toast takes no input except its own control, and never blocks a click elsewhere.
- The client never logs a whole view or a whole message, and no toast shows what the seat cannot know.

## Strategic and Tactical Differences

None until tactical battles exist.

## Several Humans

A toast only ever tells this seat about this seat's own orders and what it saw. Another seat's refusal is never shown here.

## Related Documents

- [order-lifecycle.md](order-lifecycle.md)
- [modes-and-transitions.md](modes-and-transitions.md)
- [../ui-style-guide.md](../ui-style-guide.md)
- [../ux-specification.md](../ux-specification.md)

## Known Deviations

Every channel except the map toast for errors and the stack callout waits for the console and panels work (G4.2) or later. The reference files informational toasts on the Reports tab, and the port will do the same when the tab exists.

## Open Questions

None.

## Code Entry Points

Filled in when the code is built: `MapToast` in `AgentWars.Godot/Chrome`.
