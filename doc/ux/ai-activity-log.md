# AI Activity Log

The log of the commanders' consultations, stops and turn updates at the bottom of the console's Commanders tab.

## Purpose

Give the player a running record of what the AI commanders did and what went wrong, and a one-line copy of each turn update toast. The reference's document is [ai-activity-log.md](https://github.com/michael-kitchin/agent-wars/blob/v3.10.3/doc/ux/ai-activity-log.md).

## Availability

Shown under an "Activity log" heading below the [tool groups](opponent-tab-tool-groups.md), while the console is unfolded. It is absent where the console is. The log is for this screen only: the client does not write it to a file. A console or dedicated host has no such screen, so it writes the error lines and the stop sentences to its own log file.

## Information Displayed

- A filter, "All commanders" or one AI seat by its name (the short home name when it has no nickname). A seat shows its own lines, and lines with no seat are hidden while one is chosen.
- One line for each event, which starts with the local time ("8:43:29 PM"). A line of a seat goes on with the turn tag and the seat's name ("T7 E. Turkey"), then the text. The tag takes the turn of the latest view when the line arrives.
- An error line is in the chrome's light-red error colour and an ordinary line in the chrome's text colour.
- The lines are the host's: consultation results, a reply that could not be read, a call that failed, the tools-off notice, standing-order notices and the sentences of a stop (such as "Opponent planning stopped: the model changed."). A turn update copy is a plain line with no seat, which joins the sections of the toast with spaces and has no flags or icons.
- The log never shows a key. No line is a prompt, a reply or a message.

## Inputs and Responses

### Mouse

- The text can be selected, and copied with the box's own menu or Ctrl+C. Clicks do not toggle or delete lines. The wheel scrolls it.
- Choosing a filter draws the lines again from the start.

### Keyboard

- None.

### Other

- A new line is added at the end, and the box follows the newest line until the reader scrolls up. Following resumes when the reader scrolls to the end, and when the tab is shown again.
- A new match clears the log, with the cost readout and the Reports tab.
- The text is plain: a line that looks like markup is shown as written.

## States

- Empty: no line yet in this match.
- Recording: one or more lines, newest at the bottom.

## Invariants

- A new line never replaces an older one, until the limit is reached.
- The log never mixes lines from two matches.
- An error line stays in the log even when the same text is also shown on the map.

## Strategic and Tactical Differences

The log records a battle's consultations as the reference's does, with the turn's tag and no beat. A battle's planning line counts the beat's orders in the reference's battle wording: "AI planning complete in {ms} ms: {n} movement, {n} ranged, {n} air strike(s), {n} ferry, {n} embark", where a turn's line ends with missile launches. The reference also writes a line when a battle's end cancels planning, and this port has not been checked against it.

## Several Humans

The log shows in a solo match and for an observer of this computer's own match. In a match between computers only the host player has it, with the commander controls: a guest's Commanders tab shows read-only cards ([opponent-tab-commander.md](opponent-tab-commander.md)).

## Related Documents

- [console.md](console.md)
- [opponent-tab-commander.md](opponent-tab-commander.md)
- [opponent-tab-tool-groups.md](opponent-tab-tool-groups.md)
- [notifications-and-feedback.md](notifications-and-feedback.md)

## Known Deviations

- **The newest 10,000 lines.** The reference never removes a line in a match. Here a long match of six models could slow the client, so the oldest line goes when the 10,001st arrives. The host also keeps at most 10,000 unread lines and writes one line to say how many it dropped.
- **The box stops following when the reader scrolls up.** The reference scrolls to every new line. Here a reader who scrolled up to read is not pulled down.
- **The box is 260 px high.** The reference's log fills the height that is left in the tab. Here the tab scrolls and the log is a fixed height below the cells.
- **Lines are drawn within a time budget.** A burst of lines, or a new filter over a full log, is drawn over several frames, so no frame is held up. Opening the tab with 10,000 lines in it lays the text out once, which takes about 0.15 seconds.
- **No simulated hang line.** That line belongs to the reference's developer hang simulator, which is not ported.

## Open Questions

None.

## Code Entry Points

`ActivityLog` and `ActivityLine` in `AgentWars.Presentation/Commanders`. `ActivityLogView` and `CommandersTab` in `AgentWars.Godot/Chrome`, and `MatchCommanders` and `MatchReports` in `AgentWars.Godot/Play`. `CommanderNews` and `CommanderStatusBoard.Line` in `AgentWars.Host/Commanders`.
