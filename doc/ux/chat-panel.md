# Chat Panel

The panel at the map's bottom right where the player reads messages and writes one.

## Purpose

Show the messages the host has sent this seat, and let a player stage a message to one side or to Public. A staged message goes out when the turn resolves, or with the next beat when it is written during a battle that the seat fights. It follows Electron's [chat-panel.md](https://github.com/michael-kitchin/agent-wars/blob/v3.10.3/doc/ux/chat-panel.md), with tabs in place of the recipient drop-down.

## Availability

The panel shows while a match is on screen and all of these hold:

- No playback runs and the map toast is hidden. A refusal shows on the toast, which hides the panel until the toast closes, and the typed text stays.
- "Start the next turn when every commander is ready" is unticked.
- The result screen and the knocked-out dialog are not showing.
- Messaging is available: AI messages are on in the match options, or a human seat is still in the match.

An observer has the panel, read-only. When the panel hides while its field has the focus, the field gives up the focus, so the map keys work again.

## Information Displayed

- **The tab row** sits at the top of the panel in both states. **Public** comes first while this seat may write to Public or the history holds a Public line. Then comes one tab for every other seat, human or AI, in seat order, including seats that are out. An observer gets one tab for each seat, and a Public tab once a Public line exists. A tab shows the seat's numbered flag and name, and a count chip when it has unread lines. The row wraps onto a second line when the tabs do not fit, so no tab and no count is hidden.
- **What a tab holds.** Public holds the Public lines. A seat's tab holds every other line that the seat wrote or received, so a line between two AI sides shows in both of their tabs. The host decides which lines this seat receives, and the client shows all of them.
- **Unread counts.** A tab counts the lines that arrived after it was last read, not counting lines this seat wrote. A tab is read while it is chosen and the panel is unfolded. A restart of the feed counts nothing.
- **The first choice.** Until the player picks a tab, the first tab that can be written to is chosen, and the first tab when none can. A Public tab that shows only because it holds a line, for example after a load, is therefore not chosen while a seat can be written to.
- **Two states.** Folded: the tab row, the staged lines when there are any, and the bar. Unfolded: the tab row, the chosen tab's history, the staged lines and the bar. The client opens folded. The state lasts until the client closes.
- **The bar** is one 50 px row: the expand control (32 px, the chevron points up while folded and down while unfolded, with a divider), the message field, and the send arrow (32 px). The field is 38 px high, wraps its text, scrolls inside when the text is longer, and takes at most 280 characters. Its placeholder names the chosen tab: "Write to {name}" or "Write to Public". On a tab that cannot be written to, the field is disabled and says "That side is no longer in the match.". While this seat cannot send at all, as for an observer, a knocked-out player with nobody to write to, or a player with no recipient, the bar shows the chevron and the title "Messages", and the field, send arrow and staged lines are hidden.
- **The staged lines** sit above the bar, one for each unsent draft of this seat, whatever the tab. Drafts to tabs that can be written to come first, in tab order, and a draft to a side that has left comes last. A row is the seat's flag and name, an arrow, the recipient's flag and name (Public has no flag), a colon and the text, cut with an ellipsis, with the full line as its tip, then Edit (a pencil) and cancel (a cross). A muted caption "Sent when the turn resolves." sits above the rows.
- **A line that the stand-in commander wrote** names its sender with " (stand-in)" after the name, so the other players know the player did not write it.
- **The history** groups the chosen tab's lines by turn, oldest at the top, under "Turn N" headings. Within a turn the turn's own lines go by sender seat, then recipient seat with Public last, then the order of delivery, as one block where the first of them arrived. A battle's lines keep their order of delivery around that block, so each beat's lines follow the beat before (Known Deviations). A row is the sender's flag and name, an arrow, the recipient's flag and name, a colon and the text, with this seat's own rows in semibold. A side code in a text shows as that side's name, and a changed row carries the original text as its tip. An empty tab reads "No messages yet." The history keeps its scroll place unless it was within 8 px of the bottom, the panel has just unfolded, or a different tab has just been chosen.
- **Size and place.** Its right edge is 12 px in from the map's right edge (the console's left edge) and its bottom edge 12 px in from the map's bottom. It opens as wide as the reference's message band: the smaller of the space right of the minimap panel and a third of the map, never more than the map less 24 px. The history is at most half the map's height, rounded down. The panel lies over the minimap and the map scale and under the top bar, the console, the selection panel, the toast and the popups.
- **A grip** at the top-left corner, in both states, with the diagonal cursor. A drag keeps the bottom-right corner in place, within 280 to 640 px wide and 140 px to the map's height less 24 px high. A dragged width replaces the band width in both states, and a dragged height applies while the panel is unfolded and replaces the half-the-map limit. When the staged lines do not fit, or pass 120 px, they scroll, so the bar stays in the panel. The size lasts until the client closes, also while the panel is hidden or folded.

## Inputs and Responses

- **The expand control** folds and unfolds the panel, sliding its height over 150 ms. Unfolding reads the chosen tab and scrolls the history to the latest line.
- **A tab** chooses that tab as the recipient. While the panel is unfolded, choosing it reads it and scrolls the history to the latest line.
- **Enter** in the field stages the text, unless an input method is composing, and **Shift+Enter** starts a new line. The send arrow stages too. Both are disabled while the field holds only white space, while the chosen tab cannot be written to, and while this seat is Ready. A stage that the host takes clears the field when it still holds that text. A view whose drafts hold the cleaned text for that recipient proves that it did. Text typed meanwhile stays. Staging again to the same side replaces its draft.
- **While this seat is Ready,** staging, Edit and cancel are disabled with the tip "Withdraw your Ready before you write.", because the host refuses them then. The field stays editable, so the text being typed is kept.
- **Edit** chooses that draft's tab, puts its text in the field with the caret at the end, and discards the draft. **Cancel** discards the draft. The other drafts stay.
- **Mouse.** A click, a drag or a wheel turn on the panel never reaches the map, and the pointer over the panel hides the hex tooltip. The wheel scrolls the history.
- **Keys.** Map keys do nothing while the field has the focus.
- **Keyboard order.** Tab visits Expand, the recipient tabs, the message field, Send, then each staged line's Edit and Cancel, and wraps around. The reference's page order is the same, with its recipient drop-down where the tabs are. Each takes a thin ring while it holds the focus, Enter or Space presses a tab, and a disabled control is skipped. A press with the mouse never leaves a button holding the focus, so the arrow keys still pan the map: the focus goes back to the field when it had it before the click, and is released otherwise. Escape gives the focus back to the map.
- **The default width starts past the terrain legend** while it is open beside the minimap, as the reference does, and past the minimap otherwise. It follows the legend as it opens and closes. A width that the player dragged is kept.

## States

Folded, unfolded and the slide between them. Hidden. Can send, or read only. A tab that can be written to, or one that cannot. Resized: the panel keeps the size the player dragged it to.

## Invariants

- Message text is drawn as plain text and never read as markup.
- The panel sends nothing itself except through the host's stage and cancel requests, and it holds no rule: the tabs, counts, history, drafts and visibility come from `ChatPanelState`.
- A line is delivered when the turn resolves. The host answers an accepted stage or cancel with a new view for this seat alone.
- A restart of the feed replaces the history and counts nothing as unread.

## Strategic and Tactical Differences

A line that the host marks as written in a battle shows " (battle)" after the recipient. The mark carries no battle or beat. An AI commander writes such lines in a battle against another AI side or against a human, and a human writes them to the side it fights ([commander-messages.md](../commander-messages.md)).

A message that a player writes while a battle is on goes out with the next beat, as the reference sends it, and shows the same " (battle)" mark as a commander's line. Only a human who is a party of the battle sends at a beat. Another human's draft waits for the turn. While the seat fights, the staged caption reads "Sent with the next beat." and the tips of the field and the send button say "with the next beat". The staged line shows above the field and can be edited or cancelled until the beat goes, as a staged line of a turn can, because the panel reads each new view while the battle keeps the world map's views back. The host accepts a party's draft while its battle is open even though the seat pressed Ready for the turn. A Ready seat outside the battle, or any Ready seat while the battle offers are open, is refused as at any other time.

## Several Humans

Each client shows the lines that the host sent its own seat: Public, its own lines, and every line between two AI sides. A line between another human and an AI side stays hidden until the match ends or the reader observes ([commander-messages.md](../commander-messages.md)). Public reaches every human and no AI commander. Every human sees a tab for every other human, as for every AI side. A knocked-out human may write only when the match option allows it, and then only to the humans still in the match.

## Related Documents

- [notifications-and-feedback.md](notifications-and-feedback.md)
- [reports-tab.md](reports-tab.md)
- [input-map.md](input-map.md)
- [control-tooltips.md](control-tooltips.md)
- [selection-panel.md](selection-panel.md)
- [hex-tooltips.md](hex-tooltips.md)
- [modes-and-transitions.md](modes-and-transitions.md)
- [commander-messages.md](../commander-messages.md)

## Known Deviations

- **Tabs and unread counts in place of the recipient drop-down.** This is the user's decision. The reference has one sequential history with a drop-down of the AI sides.
- **A Public tab.** Several humans can write to all humans at once, which the reference does not have.
- **"Sent when the turn resolves."** The reference says a message is sent when the player presses Ready. Here a draft is delivered at the start of the resolution (the user's decision of December 14), so the tips and the caption say so.
- **Disabled controls while Ready.** The reference's host accepts edits then. This host refuses them, so the panel disables the controls and says why.
- **The history shows the lines the host sends this seat,** not every line of the match, so a line between another human and an AI side is not in it.
- **Names carry the numbered flag,** also in the staged lines and the history. The reference's chat names only the human with a flag.
- **A battle's lines keep their order of delivery.** The reference sorts every line of a turn by sender, so in a battle all of one side's lines came before the other's answers. The user asked for the history to read in the order the lines were sent (December 27, 2026).
- **The staged lines scroll past 120 px** at any height. The reference lets them grow until the player drags a height. Six drafts would otherwise push the bar toward the top bar on a short window.

## Open Questions

None.

## Code Entry Points

`ChatPanelState`, `ChatPanelContent`, `ChatThread`, `ChatSides`, `ChatTabKey`, `ChatVisibility`, `ChatPanelSize`, `ChatTexts` and `ChatDraftEcho` in `AgentWars.Presentation/Chat`. `ChatPanel`, `ChatTabRow`, `ChatTabButton`, `ChatHistoryView`, `ChatStagedList` and `FlagWords` in `AgentWars.Godot/Chrome`, and `MatchChat` in `AgentWars.Godot/Play`.
