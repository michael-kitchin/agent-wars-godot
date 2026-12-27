# Order Lifecycle

How this seat drafts, previews, commits and cancels an order.

## Purpose

Separate queued orders from the selection and from playback, so a change to one never silently drops the others.

## Availability

Orders are given in Strategic planning, while this seat is not Ready. Nothing can be edited while Ready, because the host refuses it. Taking Ready back (Un-ready) makes the drafts editable again.

## Information Displayed

Every queued order that Ready will submit is visible in one of the four order groups of the Orders tab, and drawn on the map as a line. See [orders-tab.md](orders-tab.md) and [map-overlays.md](map-overlays.md).

## Inputs and Responses

### Where an Order Lives

| Order | Lives | Sent to the host |
|---|---|---|
| March | As a standing order on the host, from the moment it is placed | At once, as an edit |
| Ranged attack, air strike, ferry, air drop, missile launch | As a draft in the client | With Ready, in one set |

A draft belongs to the client until Ready. A resolved turn clears the drafts that were submitted. After Un-ready, or after the host refuses a Ready, the drafts stay.

A new draft of a unit replaces that unit's earlier draft of the same kind. An air unit holds at most one of strike, ferry and air drop, and the newest wins, because the host refuses a whole Ready when one unit has two of them.

### March

A double-click on a hex with a land or sea selection and no aim plans a grouped march. Each unit gets its own standing order, checked with the core's rules on the planning state. If every selected unit is already on that hex and the click missed the piece, the selection clears instead. A selection that mixes air and non-air units is refused with an error toast.

Cancelling a march from the Orders tab sends a cancel edit for that unit.

### Ferry

A double-click with an all-air selection and no aim checks whether a ferry is legal: a chain of this seat's intact airports with each hop within ferry range. An illegal ferry on empty ground clears the selection. An illegal ferry on a piece shows an error toast and keeps the selection.

### Ranged Attack

With the ranged aim on, a double-click on a hex checks the target for every selected unit. Success queues one attack per unit, turns the aim off and clears the selection. Failure shows an error toast, queues nothing, and keeps the aim and the selection. A single click does nothing.

### Air Strike

With the strike aim on, a double-click checks the target and the chosen target type: Enemy Units, Production, Airports or Seaports. Success and failure behave as for a ranged attack.

### Air Drop

With the air-drop aim on, a double-click checks one land hex within strike range for every selected air unit. The button is on only when every selected unit is an air unit with infantry aboard. Success queues one drop per air unit. The air unit stays at its airport. One illegal target queues nothing. Air drops list in the Air strikes group.

### Missile Launch

With the launch aim on, a double-click checks the target hex for every selected missile. There is no target type. Success and failure behave as for a ranged attack. Each missile launches once.

### Hover Preview

While units are selected and no aim is on, the pointer over a hex shows the route that a double-click would order. It is worked out when the pointer enters another hex. The preview drops when the selection changes and when Ready is pressed. While an aim is on, the pointer over a hex shows the line that a double-click would queue instead, as [map-overlays.md](map-overlays.md) describes: a crimson arrow from each shooting hex when every selected unit can take the order, and an X on the hex when one cannot.

While units are selected, the pointer at rest on a hex for one second also shows a tip about the order, as [hex-tooltips.md](hex-tooltips.md) describes: `Blocked: ...` when the order cannot be given (a hint that follows the pointer and hides 1.5 seconds after it stops), otherwise what slows or weakens it. A legal ranged aim also lists the opponents on the target and the odds of the shot (`Kill`, `Hurt`, `Loss`), worked out by the same estimate that the commanders' tools use on the units the seat sees. A missile launch and an air strike show no odds. The reasons come from the same checks as the double-click.

### Rejected Orders

A refused order shows its reason in the map toast, marked as an error. The reason is the core's own text, or, for a mixed selection, one of the refusals in this document. The host's refusal of an edit shows the same way.

## States

| State | Meaning |
|---|---|
| Draft | In the client, listed on the Orders tab |
| Standing | A march on the host, listed on the Orders tab |
| Submitted | Sent with Ready. The seat is Ready |
| Cleared | The turn resolved. Standing marches stay until reached or cancelled |

## Invariants

- A rejected order never replaces a queued order of the same kind for that unit.
- Right-click never cancels a queued order.
- A rejected aimed double-click never turns the aim off. An aim ends by the pressed button, a successful double-click, right-click, the panel's close control, a selection that can no longer use it, or a confirmed Dismiss.
- Every draft that Ready will submit is visible in one of the four order groups.
- The client's checks are previews. The host judges every order, and its answer always wins.

## Strategic and Tactical Differences

Loading and unloading cargo are not drafts: a cargo slot edit from the stack callout's Transport tab applies at once, and a refusal shows as the toast of any other edit. This holds in a battle too.

In a battle that the player fights, orders are drafted on the battle's map and sent with the beat's Ready. They leave the Orders tab when the beat starts to play. A march that needs more beats goes on as an order that the player can cancel, as long as its unit is still in the battle. See [tactical-battle-controls.md](tactical-battle-controls.md).

## Several Humans

Another human's orders and drafts are never drawn. Un-ready is the only way to change an order after Ready, and it is a request to the host like any other.

## Related Documents

- [selection-model.md](selection-model.md)
- [input-map.md](input-map.md)
- [modes-and-transitions.md](modes-and-transitions.md)
- [notifications-and-feedback.md](notifications-and-feedback.md)

## Known Deviations

- **Boarding orders.** A unit is loaded from the Transport tab of the stack callout, not by a boarding order. The client sends no boarding order.
- **Build queues** are not drafts: each change from the build popup applies at once ([build-popup.md](build-popup.md)). Hire orders are not drafts either: a hire order is placed and removed at once from the hire panel, and the host takes its credits when it is placed and gives them back when it is removed.

## Open Questions

None.

## Code Entry Points

`OrderPlanner`, `OrderDrafts` and `OrderRows` in `AgentWars.Presentation/Orders`, `OrderInput` in `AgentWars.Godot/Play`.
