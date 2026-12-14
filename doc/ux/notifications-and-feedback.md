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

It sits at the lower right of the map beside the console, 12 px in from the right and bottom edges, as in the reference. It is as wide as its text up to a third of that map, at least 62 px high, and at most 40% of the window's height, past which it scrolls. It uses the panel color and the normal text color of [../ui-style-guide.md](../ui-style-guide.md), at 12 px. An error has a light-red border (`#f0a8a8`), and any other message the normal one. The body is the message text and has a dismiss control. The chat panel, which uses the same corner, hides while the toast shows.

The band at the top of the map is the place of the commander message toast, not of this one.

The text of a refused order is the reason that the core's rules or the host gave, in one sentence. A refusal from the host reads the same as a refusal from the client's own check.

## Inputs and Responses

### Mouse

- A click on the dismiss control hides the toast and cancels its timer.
- A click on the toast stays on the toast. The wheel still zooms the map, unless the toast can scroll in that direction.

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

The map toast has the reference's place, size and dismiss control. Its text uses the normal text color. An error toast has an error-colored border, and an information toast has the plain border, as the reference does. No client code raises an information toast yet; the reference files those on the Reports tab, which is not built.

Dialogs (the knocked-out dialog and the match-over dialog) use the reference's modal measures: 300 px minimum width, 32 px and 24 px margins, 16 px between blocks, an 18 px semibold title, 14 px centered text and buttons with 16 px by 8 px padding. The knocked-out dialog says "End game" where the port once said "Leave". The reference has no separate match-over dialog: it opens the new-game panel with a standings section. The port keeps a modal dialog with a New game button, because the standings sit in the new-game panel's Result section, which comes with the Forces, Game Options and map preview parts of that panel. The development plan builds a plain end-of-match screen in G4.6 and replaces it with the full results screen of [Match Over](../ux-specification.md) in G4.3, and the dialog stays until then.

Banners and the chimes are new in the port. Banners are for several humans, and the user chose the chimes.

Every channel except the map toast for errors and the stack callout waits for the console and panels work (G4.2) or later. The reference files informational toasts on the Reports tab, and the port will do the same when the tab exists.

## Open Questions

None.

## Code Entry Points

`MapToast` in `AgentWars.Godot/Chrome`.
