# Reports Tab

The console tab that keeps what the map toasts showed during the current match.

## Purpose

Let the player read a turn update or a notice again after its toast has hidden.

## Availability

Shown while the console's Reports tab is selected and the console is unfolded, in every mode where the console shows. It is absent in the lobby and while loading. Reports are filed whether or not the tab is shown. A replay of a recording files none.

## Information Displayed

A seat's numbered flag stands before its name in the title of another side's loss section and in the hex sentences ("Red lost 2 hexes to you and Blue."). The flag is a small picture, drawn once for each seat. The viewer's own title and Neutral's have none.

- **Header.** "Reports", with the subtitle "this match".
- **Filter.** "Show reports from", a choice of "Everyone" and then every seat by its side name. Choosing a seat hides the messages of other seats. Turn reports and notices stay.
- **One entry for each report,** newest first, at most 200. An entry has a head and a body. The head holds the tag, a box with the turn such as "T7", then the kind in 13 px semibold: "Turn report" or "Notice" ("Message" for what a commander said in a turn). A turn report has a disabled Replay button at the right of its head, with the tip "Replay is not available in this version.". A gold dot ends the head of every entry filed since the player last left the tab.
- **The body** is a copy of the toast. Each side that lost a visible unit, a hex, or a fortification cell, whose unit was damaged or worn, or whose hex a visible missile hit, has a section: "Your Losses" for the viewer, then "{side name} Losses" for the others in seat order, then "Neutral Losses". A section holds its cause lines first, then, when step losses are on, the units that were damaged and the units that the weather wore down ("Damaged: 2nd Armor, 5th Infantry" and "Worn by weather: 7th Infantry"), then the missile sentence, the fortification sentence, and last the hex sentence. "Updates" comes after the sections and holds the deployments, fortifications, credits, hires, deserters, unfilled hire orders, the maximum-units line (the viewer's own report only), the units repaired when step losses are on ("6 units repaired: 1st Armor and 5x Infantry.", named and grouped as on a cause line, with the same flags and type pictures), the paused queues, strikes on hexes that nobody holds, and the sentence about unseen combat when there is one ("Unknown battle observed in Africa, Europe."). An observer of every side gets one summary for the whole map, merged from each seat's last report, in which a loss that two reports list counts once and the "Your Losses" section does not appear. A cause line is "Ranged attack: 1st Infantry, 2nd Armor, 4x Infantry": the units are named while a type has three or fewer, and larger counts become groups, in naval, air, armored, infantry, missile order. A lost unit has its origin flag before its name, and a group has its type's picture.
- **The tag** is "T" and the turn that was resolved. A knockout notice has the same tag.
- **With no entries,** the tab reads "No reports yet this match."
- **The rail** shows the number of reports filed while the tab was not shown, and hides it at zero. Opening the tab clears it.

## Inputs and Responses

- The filter changes which entries show. It lasts the match.
- Nothing in the list reacts to a click, as in the reference. Replay is disabled.
- Opening the tab clears the count on the rail. Leaving it, by choosing another tab or by folding the console, clears the dots, and entries filed after that get one.

## States

Folded or unfolded with another tab, and the tab showing. The log lasts the match, and a new match starts a new one.

## Invariants

- An error toast is never filed.
- A turn is reported once, after its playback ends, even when the host sends the same view again.
- A report holds only what the viewing seat saw.
- The log keeps at most 200 entries, and the count never passes the entries held.

## Strategic and Tactical Differences

A battle adds entries with the tag "B" and the beat, such as "B2", in place of the turn:

- **Each beat's losses by cause,** as a turn report, for every viewer of the battle. An observer reads every side under its name, and a player who watches another battle reads what the host sends that seat. With step losses on, each side's section also holds a "Damaged: …" line, after the cause lines and before the fortification lines, which names each sub-unit that was hit and still stands once. A sub-unit destroyed in the same beat is only under the losses. A beat without losses or damage adds none.
- **The battle summary,** as a notice, when the player's battle ends ([tactical-battle-controls.md](tactical-battle-controls.md)).
- **What a commander said in a battle,** as a message, one entry for each commander and beat: its broadcast and strategy of the beat, and the messages it wrote to the side it fights, an AI side or a human. The host marks the broadcast and strategy with their battle and beat. A message names neither, so the client knows a message's beat only while the battle is open, and after a load, or when an observer changes the side, the battle messages written earlier show with the turn's tag, one entry for each commander and turn.

The next turn report names the strategic units that the battle destroyed: "{units} destroyed in battle."

## Several Humans

Each client has its own log, made from its own seat's view. The filter lists every seat. Every human also gets a Message entry for each commander and turn, with what the host sent: the broadcasts and strategy notes of every AI side, the lines to its own seat and the lines between two AI sides. Messages between humans show in the chat panel ([chat-panel.md](chat-panel.md)).

## Related Documents

- [console.md](console.md)
- [notifications-and-feedback.md](notifications-and-feedback.md)
- [resolution-playback.md](resolution-playback.md)
- [control-tooltips.md](control-tooltips.md)

## Known Deviations

- **The lines about damaged, worn and repaired units** are not in the reference, which has no step losses. The user asked for them. Damaged and worn units are listed in the loss section of their side, with the enemy units that the seat could see being hit, and each unit counts once, a damaged unit that was also lost only among the losses. Repairs are not losses, so their line stays in "Updates", after the deployments, the other count lines and the maximum-units line. The user asked that it count a type of more than three units, as the damage and loss lines do.

- **Hex sentences name only what the viewer lost.** A seat's report says who took the hexes that seat lost, but not who held the hexes it gained, and not what the other sides traded. The reference lists every change that the viewer could see. The report was not widened for this.
- **A battle dropped before it opened adds no destroyed-in-battle line,** because the client never showed it.
- **Messages are the commanders' words only.** A Message entry holds what one commander said in one turn, as the reference's `messageReportBody` draws it: the sender with its number flag and name, the broadcast in italics after the megaphone, one `To {name}: {text}` line for each message in side order (`You` for the viewer, with no flag), and the strategy note, muted, with the commander's model at the right of the head. A flag or megaphone and its first line of text are centred on one another. Side codes in the texts are replaced by names, and a replaced text has its original as a tooltip. The entry keeps the names in use when it was filed. Later words of the same commander and turn update the entry, which moves to the top and counts once as unread; the same words again, as after a restart of the feed, change nothing. A reason for silence makes no entry. The filter finds the entries by their sender. Messages between humans show in the chat panel.
- **One toast for a turn and a knockout.** The reference shows the knockout notice as a second toast that replaces the summary. Here both are on one toast, so the summary is not hidden at once. The entries are separate, as in the reference.
- **Neutral hexes.** Strikes on hexes that nobody holds are one sentence, and strikes on hexes that Neutral holds are another, where the reference joins them.
- **The gold dot** sits at the end of the head, where the reference puts it at the entry's top right.
- **A flag for units the viewer saw or the host named.** A lost unit has its flag from a view the client showed, or from the birth record that the host sends beside the view for each casualty of the last turn, which also covers units the client never saw, such as the casualties of the turn before a load, which the host reads back from the match file, and those of every side when an observer watches all sides. A sub-unit that a battle beat's report names as lost takes the flag of its parent unit (`UnitOriginLedger.OriginOf`), so the reports of a beat and their toasts carry flags as the world map's do. A unit that neither names has no flag.
- **A group's picture** is the unit symbol of its type, the same as on the map.

## Open Questions

None.

## Code Entry Points

`ReportLog`, `ReportText`, `LossLines`, `StrikeLines`, `HexChangeLines`, `UpdateLines`, `TurnSummary`, `TurnLossSections` and `KnockoutNotices` in `AgentWars.Presentation/Reports`. `ReportsTab`, `ReportBody` and `MapToast` in `AgentWars.Godot/Chrome`, and `UnitOriginLedger` in `AgentWars.Presentation/Reports`, and `MatchReports` in `AgentWars.Godot/Play`.
