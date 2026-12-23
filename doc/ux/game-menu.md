# Game Menu

The menu under the top bar's menu button: New game, Save game, Load game, Playback, Charts, Offer tactical battles, How to play, Leave match and Quit.

## Purpose

Keep match-level actions that the player uses rarely in one place, out of the way of turn play.

## Availability

The button is the first cell of the [top bar](top-bar.md) in a match. The menu opens in Strategic planning, Waiting and Playback, and while observing. It is not on the new-game screen yet ([top-bar.md](top-bar.md), Known Deviations).

## Information Displayed

A popup under the button, 250 px wide, in the panel colors with a 1 px border, in this order:

- **New game…**
- **Save game…**
- **Load game…**
- A line.
- **Playback…**, a checkbox with its key, P, on the right.
- **Charts…**, a checkbox with its key, C, on the right. It is checked while the charts dialog is open.
- A line.
- **Offer tactical battles**, a checkbox. Its tip is the reference's: "Leave this checked if you want Ready to let you fight one melee. Uncheck it to skip that list and resolve melee as Ignore."
- **How to play**, which opens the guide in the web browser. Its tip is the reference's: "Open the How to play guide on GitHub in your web browser."
- A line.
- **Leave match**
- **Quit**

New game…, Save game…, Load game…, How to play and Quit have a 16 px icon of the reference's own paths before the label, 10 px from it, in the label's color, and dimmed with the label when the entry is disabled. Leave match is new and has none, and the checkboxes show their box.

Each entry has its tip ([control-tooltips.md](control-tooltips.md)). New game…, Save game…, Load game…, Playback…, Charts…, Offer tactical battles, How to play, Leave match and Quit work. Save game… writes a copy of the match with the system's Save dialog, and Load game… opens the Load panel, in solo play and for the host player of a match between computers, which it ends for everyone ([save-and-load.md](save-and-load.md)). Their tips follow `SaveLoadAvailability`. Playback… is checked while replay is on, and its tip is "Check to step through the turns already played. Uncheck to return to the live match. Same as the P key.", or the refusal sentence of [replay-panel.md](replay-panel.md) while replay cannot start. How to play opens `HowToPlayGuide.Url`, the guide's page on GitHub (`doc/how-to-play.md` of this repository), with the system's browser. It is enabled in every state, in solo play, in a match between computers and with the new-game screen open. When the system cannot open the browser, an error toast says "The How to play guide could not be opened in the browser." (the reference's sentence) and the log gets one line with the error's name and no address. The page shows "not found" until the repository is public.

## Inputs and Responses

### Mouse

- A click on the button opens the menu, and a second click closes it. A press anywhere else closes it.
- New game… opens the [new-game panel](new-game-dialog.md) over the running match, without a question. The match goes on. Starting a game from the panel asks.
- Leave match ends the match and opens the new-game screen, with its choices kept. A match between computers leads to the [title screen](title-screen.md) instead. In solo play it asks nothing, as in the reference, because the match is saved and Load game opens it again. In a match between computers, while the match runs, it first asks "Leave this match?" with the buttons "Leave match" and "Cancel", and a match that is over leaves without a question. The sentence follows the role (`LeaveMatchText`): a guest is told that its seat is kept for it, and a host with other players is told that the match ends for everyone and is saved.
- Quit closes the program. While a match runs it asks "Quit Agent Wars?" with the same sentence and the buttons "Quit" and "Cancel". The program ends once the match file is complete, which takes a moment at most and never more than ten seconds. The window shows "Saving the match…" until then.
- New game… is disabled while the panel is open, and its tip then reads "The new-game screen is already open."
- New game… is also disabled for a guest, and for a host while somebody else holds a seat, and its tip then reads "Leave the match first. A new game here would end this match for the other players." Leave match asks its own question there.
- Offer tactical battles flips on a click and is kept in the settings file for the next run. It is ticked at first. With the tick off, Ready skips the Fight or Ignore list and resolves every melee as Ignore does. The battle markers show either way ([tactical-battles-list.md](tactical-battles-list.md), [tactical-entry-markers.md](tactical-entry-markers.md)).
- For an observer, and in a match without battles for humans, such as one started with `battles=off`, Offer tactical battles is disabled, and its tip is that of an entry that is not available.
- A disabled entry shows its tip and does nothing.

### Keyboard

- Up and Down move between the entries that can be used, and wrap. The first of them has focus when the menu opens. Enter or Space chooses the focused entry.
- Escape closes the menu, and focus leaves it. While the menu is open, Escape does not also close a popup under it. On the question, Escape is Cancel.

## States

Closed, the start state, and open. Choosing an entry closes the menu.

## Invariants

- A disabled entry never runs an action.
- The menu closes before an entry runs.
- In solo play no match ends with a question, by Leave match, by Quit or by Start over it. A match between computers asks before Leave match and Quit.

## Strategic and Tactical Differences

The menu is the same during a battle. Leave match and the others act on the whole match, and a battle that is on screen closes with it.

## Several Humans

Leave match leaves for this client only when the player is a guest, and the seat is kept for a rejoin. When the host player leaves, the match ends for everyone. Offer tactical battles is this seat's own choice, within the match's option for battles.

## Related Documents

- [top-bar.md](top-bar.md)
- [modes-and-transitions.md](modes-and-transitions.md)
- [control-tooltips.md](control-tooltips.md)
- [input-map.md](input-map.md)

## Known Deviations

- **No "New match" and no "End match for everyone" entry,** which board 13 draws. New match is in the strip below the result ([new-game-dialog.md](new-game-dialog.md)), and the host player's Leave match ends the match for everyone after its question.
- **A host with nobody else in the match can open New game…** over it, as in solo play, also while the door is open.
- **Leave match is new.** The reference has no such entry, because its matches can be loaded again. It goes to the new-game screen with its choices kept, not to the title screen, because the reference has no title screen and starts every match from its new-game screen.
- **New game… stays enabled while a turn resolves.** The reference disables it while its Ready request runs, with the tip "New game is available again once this turn or beat finishes resolving.", because its window waits for the resolution. Here the host resolves on its own, and the new-game screen opens over the match without touching it.
- **The questions in a match between computers are new.** The reference asks nothing at Leave or Quit. Other players are involved there, which the reference has no case for.
- **How to play opens the port's own guide.** The reference opens its own guide, `doc/how-to-play.md` of the Electron game's repository. The port's guide follows the reference's structure, has no pictures yet and is not shipped in the downloads ([../how-to-play.md](../how-to-play.md)).
- **Charts… works while a match is loaded** and no dialog that needs a choice is open ([charts-dialog.md](charts-dialog.md)).
- **Escape leaves no focus on the button.** The reference gives focus back to the button. The top bar's buttons take no focus here, so that the arrow keys keep panning the map.
- **No menu on the new-game screen.** The reference's menu opens there too, with New game… disabled. Here that screen's bar has Back in the menu button's place, and every entry that would work there, Settings and Watch a recording…, has its own button on the bar.

## Open Questions

None.

## Code Entry Points

`GameMenuModel`, `GameMenuItem`, `GameMenuAction` and `GameMenuState` in `AgentWars.Presentation/Panels`. `GameMenu` and `ConfirmDialog` in `AgentWars.Godot/Chrome`, and `GameMenuHost` in `AgentWars.Godot/Play`.
