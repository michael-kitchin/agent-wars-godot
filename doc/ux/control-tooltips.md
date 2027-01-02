# Control Tooltips

The short tip on a button, box, list or readout that has no tooltip of its own on the map.

## Purpose

Say why the player would use the control, and state a limit only when the player can hit it. It follows Electron's [control-tooltips.md](https://github.com/michael-kitchin/agent-wars/blob/v3.10.3/doc/ux/control-tooltips.md).

## Availability

A tip shows whenever the pointer rests on the control, or keyboard focus arrives on it. A **disabled** control shows its tip too, because the layer finds the hovered control by its rectangle. That covers Ready while the label reads "AI:", the disabled console tabs, and Add another opponent and Start game while they give their reason. A control that another one covers, such as a button under a dialog, shows nothing.

## Information Displayed

- One panel above everything, made once and reused, in Electron's style: the bar color, a one pixel border, a two pixel corner, 12 pixel type, padding of 6 by 8, and at most 320 pixels wide. It never takes the mouse.
- The text is one sentence, letter for letter from Electron. A tip is lines of runs (plain, bold, muted, with an optional flag), which the hex tooltip uses too, with icons and a half-line gap ([hex-tooltips.md](hex-tooltips.md)).
- Disabled placeholders say "{name} is not available in this version.": the Players tab in solo play and the Replay button of a turn report. Help and the game menu's How to play are enabled and say "Open the How to play guide on GitHub in your web browser." ([game-menu.md](game-menu.md), [top-bar.md](top-bar.md)). Charts says so while it cannot open, and Offer tactical battles says so for an observer and in a match without battles for humans.
- The top bar's readouts and the player's own chip show tips too, though they are not controls ([top-bar.md](top-bar.md)). An observer's AI chips show them as well.
- Add another opponent shows "Up to N sides" while it is disabled, where N is the map's own limit, and Start game shows "At least 2 sides", "Each side needs a home" or "Two sides share a home".
- The aim buttons give Aim while off and Stop while on. A greyed reticle gives its reason, and none when it has no reason.
- The attrition mark in the stack callout says "May lose a step to the weather if it ends the turn here." ([stack-callout.md](stack-callout.md)). The viewer's own Veteran and Old Guard infantry and armor never have it. The Step losses box says "Leave this checked to make units take more than one hit to destroy. Units then cost more, and a damaged unit can be repaired in a city its side controls."
- The Build tab says "Show every build queue you own, with production, credits and fielded units against their caps. Click the selected tab to hide the console and widen the map." It is the form of the Orders, Reports and Command tips ([build-tab.md](build-tab.md)). The Forces tab says "Show your order of battle, grouped by unit type, with each unit's hex and status. Click the selected tab to hide the console and widen the map." ([forces-tab.md](forces-tab.md)).
- The chat panel's controls take the reference's sentences, with its delivery wording changed: the field says "It is sent when the turn resolves.", and so do the send arrow's and the staged lines'. A tab says "Show the messages of this side, and write to it." and the Public tab "Public reaches every human. AI commanders never see it.". While the seat is Ready, the send arrow, Edit and cancel give "Withdraw your Ready before you write." ([chat-panel.md](chat-panel.md)).
- The battle header takes the reference's sentences for the force bar, Exit Battle and the Ok of a result, with the Ok of the timed notice worded as the reference words it.
- The replay panel keeps the tips of its model. The game menu's Playback… says "Check to step through the turns and battles already played. Uncheck to return to the live match. Same as the P key." while it can be used, and the refusal sentence of the replay while it cannot ([replay-panel.md](replay-panel.md)).

## Inputs and Responses

- **Control tip:** it shows 1 s after the pointer arrives on the control. Moving on the same control does not start the wait again, and the open tip follows the pointer.
- **Hex tip:** it shows after 1 s at rest. Moving more than 6 px before it opens starts the wait again, and another hex starts it again.
- Both hide on a press, a key, the wheel, a loss of window focus, and when the control goes away. After a press, or opening or choosing in a dropdown, the control's tip stays away until the pointer leaves it.
- The tip sits 12 px right of and below the pointer, or at the control's corner for keyboard focus. At the right or bottom edge it flips to the other side.
- The layer reads the pointer's position every frame, as the map's hover does, so a tip opens at the pointer even when it has not moved since the window opened or a panel came or went under it.
- A control tip hides a hex tip, and it stays away while a tip about a blocked or risky order shows.

## States

Waiting, showing, suppressed (after a press) and blocked (by an order tip).

## Invariants

- No control uses Godot's own tooltip.
- A tip has no effect on a match and holds no private data.

## Strategic and Tactical Differences

None. The same layer serves both.

## Several Humans

Each client shows its own tips.

## Related Documents

[console.md](console.md), [selection-panel.md](selection-panel.md), [chat-panel.md](chat-panel.md), [stack-callout.md](stack-callout.md), [replay-panel.md](replay-panel.md), [new-game-dialog.md](new-game-dialog.md).

## Known Deviations

- The tips of controls that this version does not build yet come with those controls.
- The side-row buttons Pick a home at random and Remove this opponent keep tips of their own, which Electron does not have.
- The tip of Exit Battle leaves out the reference's words on bringing back world-map orders, because an observer has none. The tip of the force bar leaves out the claim that both counts are exact, because a side with fog counts only the sub-units that it sees. A player who fights a battle gets the reference's full Exit Battle sentence, its result dialog's Exit Battle tip, and the Fight, Ignore and battle marker tips, word for word (`BattleControlTips`).
- Keyboard focus shows a tip only on controls that can take focus, and most buttons here do not.

## Open Questions

None.

## Code Entry Points

`TipTiming`, `TipPlacement`, `TipText`, `ControlTips`, `ControlTipKind` and `BattleControlTips` in `AgentWars.Presentation/Tooltips`; `TooltipLayer` and the `SetTip` extension of `ControlTip` in `AgentWars.Godot/Chrome`.
