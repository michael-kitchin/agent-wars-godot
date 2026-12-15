# Notifications and Feedback

Every way the client tells the player something.

## Purpose

List the feedback channels, say which exist, and say what each is used for, so a message is not shown in two places or none.

## Availability

The map toast, the Reports tab and the stack callout are built. A turn's summary (with the sentence about fights the seat did not see, and, for an observer of every side, one summary of the whole map) and a knockout notice are informational toasts, and each is also filed in the Reports tab ([reports-tab.md](reports-tab.md)). The replay of a recording uses the map toast for "That turn could not be loaded." ([replay-panel.md](replay-panel.md)). The other channels come later.

## Information Displayed

### Channels

| Channel | Used for | Lifetime | Built |
|---|---|---|---|
| Map toast | Refused orders and errors, and the informational toasts: a turn's summary and a knockout notice | Until dismissed, or 24 seconds (the reference's `TOAST_DURATION_MS`). A new toast replaces the old one and restarts the time | Yes |
| Reports tab | A copy of every informational toast and one entry per commander dispatch | The match | Yes, for the toasts. Messages wait for the chat panel |
| Commander message toast | A commander's messages and strategy, one tab per seat | Until dismissed | No |
| Banner | Connection and waiting events of a match with several humans | While the condition lasts | No |
| Hex tooltip | The hex readout | While the pointer rests | No |
| Control tip | Why a control exists and what it takes | While the pointer rests | No |
| Bonuses tooltip | A unit's birth bonuses | While the pointer rests | No |
| Stack callout | The units in a hex | Until closed | Yes. See [stack-callout.md](stack-callout.md) |
| Chimes | One when Ready becomes usable and two at the end of a match | Instant | No |

### The Map Toast

It sits at the lower right of the map beside the console, 12 px in from the right and bottom edges, as in the reference. It is a third of that map wide, at least 62 px high and at most 40% of the window's height, past which it scrolls. It uses the panel color and the normal text color of [../ui-style-guide.md](../ui-style-guide.md), at 12 px. An error has a light-red border (`#f0a8a8`), and any other message the normal one. The body is the message text with a dismiss control (×).

The chat panel, which uses the same corner, hides while the toast shows.

The band at the top of the map is the place of the commander message toast, not of this one.

The text of a refused order is the reason that the core's rules or the host gave, in one sentence. A refusal from the host reads the same as a refusal from the client's own check.

### Dialogs

The knocked-out dialog and the match-over dialog ([modes-and-transitions.md](modes-and-transitions.md)) have the reference's modal measures, which [../ui-style-guide.md](../ui-style-guide.md) lists under Dialogs.

## Inputs and Responses

### Mouse

- A click on the dismiss control hides the toast and cancels its timer.
- A click on the toast stays on the toast. The wheel still zooms the map, unless the toast can scroll in that direction.

### Keyboard

None.

### Other

- A new toast replaces the previous one.
- A `RequestRefused` update from the host shows its text as an error toast.
- When the connection to the host ends by an error, one sentence says so.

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

- **After an error ends the match,** the client opens a dialog, "The match stopped", with the text "An error ended this match, and it cannot go on." and one button, "New game", which returns to the new-game screen. The reference has no such dialog, and the game menu that would offer the way back is not built.
- **The knocked-out dialog says "Leave"** where the reference says "End game", by the user's decision, because the match may go on for others.
- **The match-over dialog is a dialog of its own.** The reference opens its new-game panel with a Result section. G4.6 makes this a simple results screen, and G4.3 the full one ([../ux-specification.md](../ux-specification.md), Match Over).
- **How these were checked.** The toast and the two dialogs were compared with the reference's style sheets, and not side by side with the running Electron game.
- **Chimes.** `ReadyChime` in `AgentWars.Presentation` decides, `ChimePlayer` plays at the saved volume. A player who takes Ready back hears nothing when Ready is usable again. An agent cannot hear them, so the sound itself was never judged by ear.
- **Banners and the chimes are new.** Banners are for several humans, and the user chose the chimes.
- **Informational toasts.** A turn's summary shows on the toast after its playback ends, with a steel border, and is filed once for each turn. It is built from the viewing seat's own report, so it has the lines that report holds ([reports-tab.md](reports-tab.md), Known Deviations). A turn that changed nothing shows nothing. A knockout notice and a summary share one toast.
- **Other channels.** The others come later.

## Open Questions

None.

## Code Entry Points

`MapToast` and `ReportBody` in `AgentWars.Godot/Chrome`, and `MatchReports` in `AgentWars.Godot/Play`.
