# Tactical Battle Controls

Exit Battle in the battle header, and the result window that closes a battle.

## Purpose

Let an observer leave a battle between AI commanders, and show how a battle ended before the world map returns.

## Availability

Exit Battle sits in the battle header, the top bar's form during a battle, beside Settings. See [top-bar.md](top-bar.md). It is shown from the moment the battle's scene is on screen until the result window opens, and hidden when no battle is on screen. It is enabled during tactical planning and disabled while a beat plays back. The result window opens when a battle that an observer watches has ended and the rules below ask for it. A match that starts in this version shows battles only to an observer, with AI-only battles on ([new-game-dialog.md](new-game-dialog.md), [modes-and-transitions.md](modes-and-transitions.md)). A loaded match can hold a battle that a player sees (Several Humans, below).

## Information Displayed

- A button with the reference's exit icon and the label "Exit Battle", 30 px high, in the shared button colors. Its tip is in [control-tooltips.md](control-tooltips.md). It sits in a block of its own with a divider on the left.
- The result window: the sentence and one Ok button, over a dimmed map and chrome. The sentences are "{side} wins the battle.", "All units destroyed.", "Disengaged: both commanders left the battle.", "Disengaged: 3 beats passed with no fighting.", "The battle ended with no orders left to carry out.", "The battle reached its maximum of {N} beats." ({N} is the beats completed), and, after Exit Battle, "The battle was left." The words are built in `BattleResultTexts` and tested there.
- The Ok button's tip says whether a timer also closes the window.

## Inputs and Responses

### Mouse

- A click on an enabled Exit Battle sends one request and then disables the button, so a second click sends nothing. The battle ends when the host's ending notice arrives, and the result follows the rules below.
- A click on Ok closes the window and returns to the world map. It never presses Ready.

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
- Disabled: a beat plays back, the scene is opening, or this client plays a seat that is not a party of the battle.
- Result: the window is open and Exit Battle is hidden.

## Invariants

- Exit Battle is never shown together with the result window.
- Exit Battle sends one request for each press.
- Ok never presses Ready.
- The result window closes itself only as a timed notice with the checkbox on.

## Strategic and Tactical Differences

These controls exist only in a battle. During a world-map playback they are hidden. This version has no human-seat battle, so the reference's "You win!" and "You lose." sentences and the Exit Battle button of the human annihilation dialog are not built.

## Several Humans

Battles of AI commanders are seen only by an observer, and the host answers every offer for the observer, so no other seat waits for it ([../multiplayer-v1.md](../multiplayer-v1.md)). In a match that started in this client, a seat that is not the observer sees no battle.

**A loaded match** can be in a battle while a person plays ([../save-files.md](../save-files.md), A Battle After a Handover). A player who sees the hex but does not fight has Ready and Exit Battle disabled (`BattleViewer.Watches`), and the beats play by themselves. A player who is a party can ready a beat with no orders, or leave. The "Watching" tag and "World map (view only)" for watchers come with the battles that humans fight.

## Related Documents

- [modes-and-transitions.md](modes-and-transitions.md)
- [top-bar.md](top-bar.md)
- [console-command-bar.md](console-command-bar.md), for Ready in a battle
- [map-surface.md](map-surface.md)
- [control-tooltips.md](control-tooltips.md)
- [resolution-playback.md](resolution-playback.md)

## Known Deviations

- **Observer only.** The reference's human battles, with their annihilation dialog and an Exit Battle that continues into Ready, wait for the battles that humans fight. The reason is that this client has no human battle orders yet.
- **The window is the end layer's.** The reference reuses the annihilation overlay. The port keeps a window of its own beside the other end dialogs of the match screen, with the same sentences, because those dialogs already block the map and the chrome.
- **Tooltips, selection, the T key and beat reports wait for battle interaction.** The reference lets the player hover and select cells of a battle and reads a report of each beat. The port's battle is watched, and these come with the battle's orders.
- **The automatic press does not wait for the commanders' cards.** The reference presses Ready for the next beat when its own checks pass. The host here waits for every commander's plan before a beat resolves, so the press needs no wait of its own.
- **Exit Battle's tip leaves out the world-map orders.** The reference's sentence says that the world-map orders come back. An observer has none.
- **The list of units destroyed in a battle is missing from the turn's report.** The host does not send it. It waits for battle interaction.
- **Leaving a battle does not stop the model calls still running.** The reference cancels them. The host drops their plans, so the result is the same, but the calls finish.
- **Settings shows the two battle options and does not change them during a match.** The host seat cannot yet send the change from the screen ([settings.md](settings.md)).
- **Replay does not reach the battle.** The reference's P key replays a battle's beats. The port's replay panel is for recordings and has no battle beats.

## Open Questions

None.

## Code Entry Points

`BattleExit`, `BattleEndRules`, `BattleNoticeClock` and `BattleResultTexts` in `AgentWars.Presentation/Battles`, and `BattleHeader`, `BattleEnding`, `BattleResultDialog` and `BattleHost` in `AgentWars.Godot/Battles`.
