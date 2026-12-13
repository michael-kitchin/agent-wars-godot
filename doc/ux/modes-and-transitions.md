# Modes and Transitions

The client is in one primary mode at a time. A few conditions, such as a wait on commanders, change a control inside a mode without replacing the mode.

## Purpose

Name the modes this client has, what starts and ends each one, and what planning state survives the change. Later documents use these names only. The full table of modes, including those that need lobbies and networks, is in [../ux-specification.md](../ux-specification.md).

## Availability

These are the modes after G4.1: Lobby (this client's own matches only), Strategic planning, Waiting, Resolving, Playback, Knocked out, Observe and Match over. Join, Battle offer, Battle and Annihilation arrive with later milestones.

## Information Displayed

### Lobby

The new-game screen, laid out as the reference's setup panel: the map, two to the map's maximum of sides, each side's home with a randomize button, an Observe only choice and Start. See [new-game-dialog.md](new-game-dialog.md). The title screen, game options and map preview come later. A map's packs must be installed to be listed.

Start leads to a loading screen with the map's name, the current step (map data, terrain, starting the match), a moving indicator, and Cancel. Cancel frees what was loaded and returns to the lobby with its choices kept. A load error shows one sentence and Back.

### Strategic Planning

The top bar, the map and the console. The top bar shows "Turn N · Planning" with the date. This seat can pan and zoom, select, give orders, and press Ready. The status line of the console footer names the commander state.

While a commander is thinking, Ready is disabled and reads "AI: {m:ss} (x{n})", where m:ss is the longest current wait and n counts commanders still planning. In this build the scripted commanders answer in milliseconds, so the wait is rarely seen.

### Waiting

Ready was pressed. The button reads Un-ready, with "Waiting on {n}" below it, where n counts every seat still in the match that isn't ready, or "AI: {m:ss} (x{n})" when only AI seats are left. In a match with more than one human, the first state reads "{ready} of {humans} ready". The map is usable. Orders and selection are frozen. Un-ready takes Ready back and returns to Strategic planning, with the drafts as they were.

### Resolving

The host is resolving the turn. The button reads "Ready" and is disabled, as in the reference. Nothing can be edited.

### Playback

The turn's resolution plays on the map, stage by stage, with dice chips. The date block already shows the next turn. The button still reads "Ready" and is disabled. Map gestures that change orders or the selection are ignored. Pan, zoom and right-click work, and the selection panel's close control clears the selection. Playback has no skip or pause. It ends when its last stage ends. A turn in which nothing happens goes straight to planning. See [resolution-playback.md](resolution-playback.md).

### Knocked Out

When a turn knocks this seat out and the match goes on, a dialog titled "You're out" opens after that turn's playback. It says who knocked this seat out ("{OutBy} knocked you out on turn {N}.") or, when no side is credited, why, and then "You placed {ordinal} of {n}." Watch the rest closes the dialog and observes every side, with the checkbox "Start the next turn when every commander is ready" ticked. Leave ends the match and returns to the lobby. The map, bar and console take no input while the dialog is open. A match that ends in the same turn shows only the match-over dialog.

### Observe

A match with no human seat in play: a match started as Observe only, or after Watch the rest. The top bar says "Observing" and lists every seat. View as offers "All sides, no fog" and then each seat. A knocked-out seat is disabled. The Orders tab is disabled, and selection and orders are off. A click selects the hex only.

The button reads "Ready", as in the reference. It is enabled when every commander still in the match is ready and playback is over. The footer holds the checkbox "Start the next turn when every commander is ready", unticked at first. While it is ticked, the next turn starts by itself, and the camera frames the visible units once per turn.

The host allows observing only when no human seat is still playing. See [../multiplayer-v1.md](../multiplayer-v1.md).

### Match Over

A dialog with the reference's heading and New game. The heading is "You placed {ordinal} of {n}." when this client played a seat, "{Winner} wins." with the winner's numbered seat flag when it only watched, or "No side won." It opens after the last turn's playback. New game returns to the lobby. The full results screen with its standings table comes later.

## Inputs and Responses

### Transitions

| From | To | When |
|---|---|---|
| Lobby | Loading, then Strategic planning or Observe | Start, when the first view arrives |
| Loading | Lobby | Cancel, or Back after an error |
| Strategic planning | Waiting | Ready |
| Waiting | Strategic planning | Un-ready |
| Waiting | Resolving | Every commander is ready |
| Resolving | Playback | The host sent the turn's playback and the next view |
| Playback | Strategic planning | The last stage ended |
| Playback | Knocked out | The last stage ended and this seat was knocked out |
| Playback | Match over | The last stage ended and the match ended |
| Knocked out | Observe | Watch the rest |
| Knocked out, Match over, Observe | Lobby | Leave, New game |

### Carried Across a Transition

- Resolving to Strategic planning: submitted drafts are cleared. Standing marches stay.
- Un-ready: drafts, selection and the camera stay as they were.
- A new view while the camera is moving: the board updates at once, and the camera stays where the player left it.
- Any way back to the lobby frees the match and the terrain. The lobby keeps the last choices.
- Selection clears on knockout, on Observe and at the end of the match. The selection panel closes with it.

## States

Ready's states and the checkbox are described in [console-command-bar.md](console-command-bar.md).

## Invariants

- Waiting on commanders is a condition on Ready inside Strategic planning, not a mode. It never locks the map or the console.
- Ready never ends the turn while the match is over, while a Ready request is in flight, or while playback runs.
- Observe never selects a unit and never queues an order.
- Closing the window or leaving a match never freezes the window, and nothing writes to the engine's log after the match is gone.
- The knocked-out and match-over dialogs close only by an explicit choice.

## Strategic and Tactical Differences

Strategic only. Tactical battles, the battle offer, annihilation, replay and the charts overlay come with later milestones.

## Several Humans

The client plays one seat in G4.1. A seat that is not Ready shows as Planning in every other seat's top bar, and the Ready button counts the humans that have pressed it. The host owns every wait, so another client's animation never holds this one.

## Related Documents

- [../ux-specification.md](../ux-specification.md)
- [selection-model.md](selection-model.md)
- [input-map.md](input-map.md)
- [order-lifecycle.md](order-lifecycle.md)
- [notifications-and-feedback.md](notifications-and-feedback.md)

## Known Deviations

- Join, the title screen, the game menu, Battle offer, Battle, Annihilation, replay and the charts overlay are not built. They come with the milestones named in [../devleopment-plan-godot-v2.md](../devleopment-plan-godot-v2.md).
- Scripted commanders never knock a side out or end a match, so the two dialogs have been seen only by opening them from a script.
- The match-over dialog still reads "{Winner} won." for everyone, under a title of its own. The client's button still reads Resolving, Playback and Next turn, and View as offers "All sides". The wording above replaces these in G4.1, where the interface is compared with the reference.
- The knocked-out dialog offers Leave, where the reference offers "End game" and then shows the standings. The user chose Leave, because the match may go on for others.
- Waiting and Un-ready are not in the reference. They exist because several humans can be in one match.
- The knocked-out and match-over dialogs are short, by the user's decision. The reference's standings, placing text and model cost wait for the results screen.
- Playback has no sight cue lines, because the host has no match option for them.

## Open Questions

None.

## Code Entry Points

`GameClient` and `MatchSession` in `AgentWars.Godot/Play`, `EndDialogLayer`, `KnockedOutDialog` and `MatchOverDialog` in `AgentWars.Godot/Chrome`, `EndDialogs` and `AutoAdvance` in `AgentWars.Presentation/Panels`, `ReadyState` and `ConsoleState` in `AgentWars.Presentation/Panels`.
