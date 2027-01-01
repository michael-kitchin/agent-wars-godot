# Tactical Battle Controls

Exit Battle in the battle header, the orders and Ready of a battle that a player fights, and the result window that closes a battle.

## Purpose

Let an observer leave a battle between AI commanders, let a player give orders, press Ready and leave a battle that the player fights, and show how a battle ended before the world map returns.

## Availability

Leaving a battle cancels the model calls that the battle still has running, as the reference does. Exit Battle sits in the battle header, the top bar's form during a battle, beside Settings. See [top-bar.md](top-bar.md). It is shown from the moment the battle's scene is on screen until the result window opens, and hidden when no battle is on screen. It is enabled during tactical planning and disabled while a beat plays back.

The result window opens when a battle has ended and the rules below ask for it.

The client shows a battle to an observer of a match with AI-only battles on ([new-game-dialog.md](new-game-dialog.md)) and to a player who fights one, from the Tactical Battles list or a marker ([tactical-battles-list.md](tactical-battles-list.md), [tactical-entry-markers.md](tactical-entry-markers.md), [modes-and-transitions.md](modes-and-transitions.md)). A loaded match can also hold a battle of other sides that a player sees (Several Humans, below).

## Information Displayed

- A button with the reference's exit icon and the label "Exit Battle", 30 px high, in the shared button colors. Its tip is in [control-tooltips.md](control-tooltips.md). It sits in a block of its own with a divider on the left.
- The result window of an observer: the sentence and one Ok button, over a dimmed map and chrome. The sentences are "{side} wins the battle.", "All units destroyed.", "Disengaged: both commanders left the battle.", "Disengaged: 3 beats passed with no fighting.", "The battle ended with no orders left to carry out.", "The battle reached its maximum of {N} beats." ({N} is the beats completed), and, after Exit Battle, "The battle was left." The words are built in `BattleResultTexts` and tested there.
- The Ok button's tip says whether a timer also closes the window.
- The result window of a player who fights: the sentence ("You win!", "You lose." or "All units destroyed."), the battle summary under it, and one Exit Battle button with its own tip.
- The battle summary: the beats fought and, for each side, the sub-units lost and destroyed. It says since which beat when the client missed some, and "No beats fought." when there were none. Only a player who fought gets it. It is also filed in Reports as a notice, and after the header's Exit Battle it shows as a toast.
- The orders of a battle, the Orders tab, the panels, the tooltips with odds, the cargo tab and the T key work as the world map's do, on the battle's cells ([selection-model.md](selection-model.md), [orders-tab.md](orders-tab.md), [hex-tooltips.md](hex-tooltips.md)). A beat's report, with its losses by cause, shows as a toast and in Reports under the tag "B{n}" ([reports-tab.md](reports-tab.md)).
- With step losses on, a sub-unit that was hit and still stands shows it: its piece cracks ([map-surface.md](map-surface.md)), its callout row has a damage mark ([stack-callout.md](stack-callout.md)) and its tip gives its hits left ([hex-tooltips.md](hex-tooltips.md)). A watcher sees the same.
- A march's line is solid for this beat and dashed for the beats after it, along the way that the unit will take. Units of one stack that march to different cells each show their own line.
- When a beat resolves, its orders leave the Orders tab and its count before the beat plays back. Only the marches that go on stay, for units that are still in the battle.

A neon line lies on each edge between neighboring cells that hold opposing sub-units, as on the world map (Front Lines, [map-surface.md](map-surface.md)).

The battle's map shows the weather of its hex for its strategic turn on every one of its hexes, as the world map draws it ([map-surface.md](map-surface.md), Weather).

## Inputs and Responses

### Mouse

- A click on an enabled Exit Battle sends one request. Further clicks send nothing unless the host refuses the first. The battle ends when the host's ending notice arrives, and the result follows the rules below.
- A click on Ok closes the window and returns to the world map. It never presses Ready.
- For a player, Exit Battle in the dialog closes it and leaves the battle. Escape and a click outside do nothing. A player's own header Exit shows no dialog. In both cases Ready is then pressed for the player ([modes-and-transitions.md](modes-and-transitions.md)).
- For a player, Ready sends the orders drafted for the beat, with no automatic fire added, and the header's Exit is disabled until the next beat arrives or the host refuses. A refused beat shows the host's reason as a toast, and a refused Exit shows "Could not exit tactical battle." Either gives the buttons back.

### Keyboard

- None. Escape does not press Exit Battle and does not close the result window.

### Other

- For an observer, the result follows the ending and the state of the "Start the next turn when every commander is ready" checkbox (`BattleEndRules`):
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
- Exit Battle never has more than one request open.
- A battle between a player and an AI side, or Neutral, ends only when a side is wiped out or the player leaves. The beat limit and the rule of three beats with no fighting end battles between AI sides, as in the reference. A battle between two humans has a beat limit of its own and no rule about quiet beats. The host logs its beat limit for every match, also where no battle can use it.
- Ok never presses Ready. The game presses it, once, after a battle that the player fought.
- The result window closes itself only as a timed notice with the checkbox on.

## Strategic and Tactical Differences

These controls exist only in a battle. During a world-map playback they are hidden. The reference's "You win!" and "You lose." sentences and the Exit Battle button of the human annihilation dialog are built for a player who fights. The result waits until the last beat has played.

## Several Humans

Battles of AI commanders are seen only by an observer, and the observer's client answers every offer at once, so no other seat waits for it ([../multiplayer-v1.md](../multiplayer-v1.md)). In a solo match a player sees only the battle the player fights. In a match between computers, a seat that is not a party shows as waiting.

**Watching.** A seat that sees the hex of a battle between others gets the banner of [match-banners.md](match-banners.md) with a Watch button. A seat that does not see the hex gets the banner without it.

- The battle's updates are held until Watch is pressed, so it never opens by itself over the watcher's own planning.
- A click on a piece opens the unit popup as on the world map, read-only ([stack-callout.md](stack-callout.md)). An observer opens none, there or here.
- The watcher's header carries a "Watching" tag whose tip says that nothing here can be changed. The beats left show, Ready is disabled and reads "Watching", and the exit reads "World map (view only)".
- That exit and Escape only close the view on this client and send nothing, so the battle goes on for its parties. While a popup is open, Escape closes the popup only, and the next press closes the view (`WatchEscape`).
- The view closes by itself when the battle ends or the seat loses sight of the hex.

**The beat clock.** When it runs out, the host asks the party for its draft (`sendNow`) and the client answers with `timedBeatReady`. A draft the host cannot keep is dropped with a toast.

**A loaded match** can be in a battle while a person plays ([../save-files.md](../save-files.md), A Battle After a Handover). A player who sees the hex but does not fight has Ready and Exit Battle disabled (`BattleViewer.Watches`), and the beats play by themselves. A player who is a party plays the battle on from the saved beat, with every order. When a seat is handed over within a beat, the host takes the beat's plans back, and Ready and Exit Battle work again (`BattleViewer.ChangedHands`).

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
- **A watcher has a tag and a tip, not the board's "Watching this battle" side panel.** The note that a watcher sees only its own sight and can give no order is the tag's tip only. A paused battle has no screen of its own: the strip at the top of the map, which stays visible inside a battle, says that the battle is paused and whom it waits for ([match-banners.md](match-banners.md)).
- **Parts of board 04 that are left out:** the "Live battle, both sides human" notice, the "Battles this turn" list, the battle's own chat in the console, the battle states on the seat chips, and the sentence "{name} is ready. Waiting on you." The chat panel is the same inside a battle.
- **A boarding is sent only as a cargo edit,** never with a beat's orders, so that the host checks it at once and the player sees at the slot whether it holds. A boarding in a beat's orders that the beat's fire makes impossible is dropped by the host and the beat is played.
- **The tip of a battle's cell leaves out** what [hex-tooltips.md](hex-tooltips.md) lists.
- **Scripted commanders do not march in a battle** and only fire automatically, by the user's decision. The reference has no scripted commanders.
- **The window is the end layer's.** The reference reuses the annihilation overlay. The port keeps a window of its own beside the other end dialogs of the match screen, with the same sentences, because those dialogs already block the map and the chrome.
- **The automatic press does not wait for the commanders' cards.** The reference presses Ready for the next beat when its own checks pass. The host here waits for every commander's plan before a beat resolves, so the press needs no wait of its own.
- **An observer's Exit Battle tip leaves out the world-map orders.** The reference's sentence says that the world-map orders come back. An observer has none; a player's tip says so.
- **A spinner while a battle opens.** The reference opens its battle at once. Here a 32 px spinner shows in the middle of the map area when opening takes more than 2 seconds ([notifications-and-feedback.md](notifications-and-feedback.md), Machine Work).

## Open Questions

None.

## Code Entry Points

`BattleExit`, `BattleEndRules`, `BattleNoticeClock` and `BattleResultTexts` in `AgentWars.Presentation/Battles`, `HumanBattleSteps`, `AutomaticReady` and `BattleOpening` in `AgentWars.Presentation/Battles/Entry`, `BattleSummary` and `HumanBattleResult` in `AgentWars.Presentation/Battles/Reports`, and `BattleHeader`, `BattleEnding`, `BattleResultDialog`, `BattleHost`, `HumanBattle` and `BattleOpener` in `AgentWars.Godot/Battles`.
