# Tactical Battle Controls

Exit Battle in the battle header, the orders and Ready of a battle that a player fights, and the result window that closes a battle.

## Purpose

Let an observer leave a battle between AI commanders, let a player give orders, press Ready and leave a battle that the player fights, and show how a battle ended before the world map returns.

## Availability

Exit Battle sits in the battle header, the top bar's form during a battle, beside Settings. See [top-bar.md](top-bar.md). It is shown from the moment the battle's scene is on screen until the result window opens, and hidden when no battle is on screen. It is enabled during tactical planning and disabled while a beat plays back. The result window opens when a battle that an observer watches has ended and the rules below ask for it. The client shows a battle to an observer of a match with AI-only battles on ([new-game-dialog.md](new-game-dialog.md)) and to a player who fights one, from the Tactical Battles list or a marker ([tactical-battles-list.md](tactical-battles-list.md), [tactical-entry-markers.md](tactical-entry-markers.md), [modes-and-transitions.md](modes-and-transitions.md)).

## Information Displayed

- A button with the reference's exit icon and the label "Exit Battle", 30 px high, in the shared button colors. Its tip is in [control-tooltips.md](control-tooltips.md). It sits in a block of its own with a divider on the left.
- The result window: the sentence and one Ok button, over a dimmed map and chrome. The sentences are "{side} wins the battle.", "All units destroyed.", "Disengaged: both commanders left the battle.", "Disengaged: 3 beats passed with no fighting.", "The battle ended with no orders left to carry out.", "The battle reached its maximum of {N} beats." ({N} is the beats completed), and, after Exit Battle, "The battle was left." The words are built in `BattleResultTexts` and tested there.
- The Ok button's tip says whether a timer also closes the window.
- For a player who fights the battle: the sentence ("You win!", "You lose." or "All units destroyed."), the battle summary under it, and one Exit Battle button with its own tip. The summary lists the beats fought and, for each side, the sub-units lost and destroyed, and says since which beat when the client missed some. It is shown only to a player who fought. It is also filed in Reports as a notice, and a header Exit shows it as a toast, because the reference shows no dialog after Exit.
- The orders of a battle, the Orders tab, the panels, the tooltips with odds, the cargo tab and the T key work as the world map's do, on the battle's cells ([selection-model.md](selection-model.md), [orders-tab.md](orders-tab.md), [hex-tooltips.md](hex-tooltips.md)). A beat's report, with its losses by cause, shows as a toast and in Reports under the tag "B{n}" ([reports-tab.md](reports-tab.md)).

## Inputs and Responses

### Mouse

- A click on an enabled Exit Battle sends one request and then disables the button, so a second click sends nothing. The battle ends when the host's ending notice arrives, and the result follows the rules below.
- A click on Ok closes the window and returns to the world map. It never presses Ready.
- For a player, Exit Battle in the dialog closes it and leaves the battle. Escape and a click outside do nothing. A player's own header Exit shows no dialog. In both cases Ready is then pressed for the player ([modes-and-transitions.md](modes-and-transitions.md)).
- For a player, Ready sends the orders drafted for the beat, with no automatic fire added, and the header's Exit is disabled until the next beat arrives or the host refuses. A refusal of Exit or of the beat shows its text as a toast and gives the button back.

### Keyboard

- None. Escape does not press Exit Battle and does not close the result window.

### Other

- The result follows the ending and the state of the "Start the next turn when every commander is ready" checkbox (`BattleEndRules`):
  - With the checkbox on, a battle that ended by elimination, mutual loss or with no orders left leaves at once. One that ended at the beat limit, by both commanders leaving or by quiet beats shows the window for 3 seconds, then closes it. Ok closes it sooner. If the checkbox is unticked during those seconds, the window waits for Ok.
  - With the checkbox off, every ending that has a sentence shows the window and waits for Ok.
  - A battle that this client left shows "The battle was left." under the same rule.
- When the result window opens, the Settings dialog closes. The map and the chrome take no input while it shows.
- Views and results of the world match that arrive while a battle shows are held and shown when the battle closes ([modes-and-transitions.md](modes-and-transitions.md)).

## States

- Hidden: no battle on screen, or the result window open.
- Enabled: tactical planning.
- Disabled: a beat plays back, or the scene is opening.
- Result: the window is open and Exit Battle is hidden.

## Invariants

- Exit Battle is never shown together with the result window.
- Exit Battle sends one request for each press.
- Ok never presses Ready. The game presses it, once, after a battle that the player fought.
- The result window closes itself only as a timed notice with the checkbox on.

## Strategic and Tactical Differences

These controls exist only in a battle. During a world-map playback they are hidden. The reference's "You win!" and "You lose." sentences and the Exit Battle button of the human annihilation dialog are built for a player who fights. The result waits until the last beat has played.

## Several Humans

Battles of AI commanders are seen only by an observer, and the host answers every offer for the observer, so no other seat waits for it ([../multiplayer-v1.md](../multiplayer-v1.md)). A player sees only the battle the player fights. A seat that is not a party shows as waiting and sees no battle on this client. The "Watching" tag and "World map (view only)" for watchers come with the multiplayer milestone.

## Related Documents

- [modes-and-transitions.md](modes-and-transitions.md)
- [top-bar.md](top-bar.md)
- [console-command-bar.md](console-command-bar.md), for Ready in a battle
- [map-surface.md](map-surface.md)
- [control-tooltips.md](control-tooltips.md)
- [resolution-playback.md](resolution-playback.md)

## Known Deviations

- **The end summary has no counterpart in the reference.** The port counts the sub-units lost and destroyed on the client, shows the count in the result dialog and files it in Reports, by the user's decision. The host records none of it.
- **The result waits until the last beat has played.** The reference shows it at once. The user decided this on December 17, 2026.
- **One human plays on each client.** Watching another player's battle, the beat timer and the screen for a paused battle wait for the multiplayer milestone.
- **A message written during a battle goes out when the turn resolves and has no mark.** The reference sends it with the beat. The line that a reader gets carries the " (battle)" mark.
- **A march of more than one beat stays as an order** that the player can cancel, as in the reference.
- **A boarding is sent only as a cargo edit,** never with a beat's orders, because a boarding refused after fire leaves side effects in the host, a bug kept from the reference.
- **A battle hex's tip leaves out the lone-token bonuses,** and the T key hides only the terrain fill and the ticks.
- **Scripted commanders do not march in a battle** and only fire automatically.
- **The window is the end layer's.** The reference reuses the annihilation overlay. The port keeps a window of its own beside the other end dialogs of the match screen, with the same sentences, because those dialogs already block the map and the chrome.
- **The automatic press does not wait for the commanders' cards.** The reference presses Ready for the next beat when its own checks pass. The host here waits for every commander's plan before a beat resolves, so the press needs no wait of its own.
- **An observer's Exit Battle tip leaves out the world-map orders.** The reference's sentence says that the world-map orders come back. An observer has none; a player's tip says so.
- **The strategic units a battle destroyed** show in the report of the turn that follows, as "{units} destroyed in battle.", from the end notice. A battle that was dropped before it opened adds none.
- **Leaving a battle does not stop the model calls still running.** The reference cancels them. The host drops their plans, so the result is the same, but the calls finish.
- **Settings shows the two battle options and does not change them during a match.** The host seat cannot yet send the change from the screen ([settings.md](settings.md)).
- **Replay does not reach the battle.** The reference's P key replays a battle's beats. It waits for the match recorder, and the port's replay panel is for recordings.

## Open Questions

None.

## Code Entry Points

`BattleExit`, `BattleEndRules`, `BattleNoticeClock` and `BattleResultTexts` in `AgentWars.Presentation/Battles`, `HumanBattleSteps`, `AutomaticReady` and `BattleOpening` in `AgentWars.Presentation/Battles/Entry`, `BattleSummary` and `HumanBattleResult` in `AgentWars.Presentation/Battles/Reports`, and `BattleHeader`, `BattleEnding`, `BattleResultDialog`, `BattleHost`, `HumanBattle` and `BattleOpener` in `AgentWars.Godot/Battles`.
