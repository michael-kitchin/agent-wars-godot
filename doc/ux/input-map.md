# Input Map

Mouse and keyboard bindings of the Godot client. Element documents own the response once an input reaches an element.

## Purpose

Say which input does what, and which binding wins when two surfaces could handle the same key.

## Availability

These bindings apply while the client shows a match. The new-game screen has the bindings of its own controls only, and no key starts the match.

## Information Displayed

None. This document lists bindings.

## Inputs and Responses

### Mouse

| Input | Context | Result | Details in |
|---|---|---|---|
| Drag | Map | Pans the camera | [map-surface.md](map-surface.md) |
| Wheel | Map | Zooms toward the pointer, so that the ground under it stays under it, easing over 0.18 seconds |
| Shift-drag | Map | Draws a box and glides to it on release. Escape cancels it | [map-surface.md](map-surface.md) |
| Click | Map | Selects a hex or a stack, or opens the stack callout | [selection-model.md](selection-model.md) |
| Shift-click | Map | Toggles one unit, or opens the callout when a plain click would | [selection-model.md](selection-model.md) |
| Double-click | Map | With no aim: plans a march or a ferry, or clears the selection. With an aim on: places that order | [order-lifecycle.md](order-lifecycle.md) |
| Right-click | Map | Clears the selection, the hover preview and every aim. Queued orders stay | [selection-model.md](selection-model.md) |
| Rest | Map | After 1 s on a hex, shows its tooltip unless a unit is selected and no turn plays back. Shift shows it while a unit is selected | [hex-tooltips.md](hex-tooltips.md) |
| Click | Panel, bar, console | Goes to the panel and never reaches the map | each element |
| Click | Minimap | Nothing. The minimap shows the view and takes no click | [minimap.md](minimap.md) |
| Click | Press outside a popup | Closes that popup | [stack-callout.md](stack-callout.md) |

A press on a panel never starts a pan. A drag that began on the map keeps panning even when the pointer crosses a panel.

### Keyboard

| Key | Result | Details in |
|---|---|---|
| W, A, S, D, arrows | Pan. Opposite keys cancel | [map-surface.md](map-surface.md) |
| Q, E | Turn the camera at the Rotation speed of Settings, unless Rotation is off. Turning keeps the zoom, except that at the global map's widest views it brings the camera in | [map-surface.md](map-surface.md) |
| C | Opens or closes the charts dialog, unless text is being typed or the game menu is open. While it is open no other key acts on the map | [charts-dialog.md](charts-dialog.md) |
| N | Selects the next idle unit and glides the camera to it, on any console tab, unless text is being typed, a modifier is held, or the charts, the game menu, Settings or an end dialog is open | [forces-tab.md](forces-tab.md) |
| Home | Glides the camera back to the view that the match opened with | [map-surface.md](map-surface.md) |
| `=`, `+`, `-`, numpad plus and minus | Zoom one step on the middle of the view, easing over 0.18 seconds | [map-surface.md](map-surface.md) |
| T, held | Hides the terrain's fill, and shows the hex codes, the tech icons and the production panel of every hex. Letting go, a lost window focus, a modifier key or a text field that has focus ends it | [map-surface.md](map-surface.md) |
| Escape | Closes one thing per press, in the order below | below |
| Enter | In the chat panel's field: stages the text. A blank field stages nothing | [chat-panel.md](chat-panel.md) |
| Shift+Enter | In the chat panel's field: starts a new line | [chat-panel.md](chat-panel.md) |

Keys not listed here do nothing. A text field that has focus keeps its own keys, and the pan keys do not act while it has focus.

### Escape

One thing closes per press:

1. The charts dialog, when it is open. It stays in front of everything else while it is open.
2. A question, when one is open, which it cancels.
3. The game menu, when it is open.
4. Settings, when it is open.
5. The new-game panel when it floats over a match, which returns to the match. The panel in its result state is not closed: it needs New game.
6. The stack callout, including one that is scheduled but not open yet.
7. Nothing else.

In a replay of a recording or of a match, Escape leaves it when nothing above is open. The replay's other keys, P among them, are in [replay-panel.md](replay-panel.md).

P turns the replay of the match's past turns and battle beats on, on the world map and inside a battle, and leaves it again. While replay cannot start, such as while a turn or beat resolves, P shows a sentence. It does nothing while the new-game screen over a running match, an end dialog, the Settings dialog, a question or a text field has the keys. Over a finished match it works on the result screen.

Escape never closes the new-game screen unless it floats over a match, and never closes the knocked-out dialog or the result screen, which need an explicit choice. It also leaves an aim, a selection and a loading screen alone. Right-click clears an aim and a selection, and the loading screen has a Cancel button. The startup splash ([title-screen.md](title-screen.md)) takes no key, pad or mouse input, and closing the window still works on it. The still picture of a start on the preloaded global map ([new-game-dialog.md](new-game-dialog.md)) takes none either, and has no Cancel.

## States

| Mode | Map input |
|---|---|
| Strategic planning | All of the above |
| Ready, Resolving | Camera input only. Selection and orders are frozen. Right-click still clears the selection |
| Replay over a match | Camera input only. The selection is cleared, and nothing can be selected or ordered |
| Playback | Camera input, right-click, and the selection panel's close control. No order can be given |
| Observe | Camera input. A click selects the hex only |
| Knocked out, Match over | The dialog takes input. The camera behind it works |

## Invariants

- Control and Alt never pan the map and never toggle a unit.
- Right-click on the map never shows a context menu.
- Double-click on the map never zooms.
- A key that panned never keeps panning after focus moves into a field or the window loses focus.
- Camera input reads only what no panel took.

## Strategic and Tactical Differences

Escape on the Tactical Battles list answers Ignore and does nothing else ([tactical-battles-list.md](tactical-battles-list.md)). Escape does not press Exit Battle and does not close the battle's result window ([tactical-battle-controls.md](tactical-battle-controls.md)).

T, held, hides the terrain fill and the fortification walls of a battle. The camera keys act on the battle's own camera while a battle is on screen, and the world map's camera keeps its place.

## Several Humans

Keys and clicks act on this client's seat only. No input is ever sent to another seat's client.

## Related Documents

- [selection-model.md](selection-model.md)
- [order-lifecycle.md](order-lifecycle.md)
- [modes-and-transitions.md](modes-and-transitions.md)

## Known Deviations

- **Q, E and Home** are new, for the camera that the user chose.
- **The keys zoom on the middle of the view.** Only the wheel zooms toward the pointer, as the reference's map does.
- **One zoom step** is 1.15 times, for the keys and the wheel. The reference uses its map's zoom delta.
- **T is polled,** so a release can never be missed. It works with no modifier key down and while no line or text editor has the focus.
- **In the map proof,** Escape closes a battle.

## Open Questions

None.

## Code Entry Points

`CameraRig` and `MapInput` in `AgentWars.Godot`.
