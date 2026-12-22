# Commanders Tab Tool Groups

The Tool groups section of the console's Commanders tab: the tool groups that the commanders' models may use, and the rule for when they are consulted.

## Purpose

Let the player turn tool groups on or off, and see how many times each group was used in the present consult across every commander. The reference's document is [opponent-tab-tool-groups.md](https://github.com/michael-kitchin/agent-wars/blob/v3.10.3/doc/ux/opponent-tab-tool-groups.md).

## Availability

Shown on the Commanders tab below the cards and above the [AI activity log](ai-activity-log.md), while the console is unfolded. It is absent where the console is. A match between computers has no such section ([Several Humans](#several-humans)).

## Information Displayed

- The heading "Tool groups", with "uses this consult, all" at its right in muted type.
- Two columns of cells. A cell has a count button and the group's label. The groups are those of `ToolGroups.Registry` in this order: Precomputation, Planning, Assessment, Estimation, Memory, Orders, Production. The last cell is Events.
- The count is the sum, over every commander, of the uses that the commander reported in its present consult. The host sets a commander's count to zero when its consult starts, so the cell shows 0 for a group that nobody has used. Precomputation counts the assessments that the briefing was built from (the commander's units and the hexes that hold other sides' units), and Events counts the subscriptions that the applied answer set, both as in the reference. Events is a rule and not a tool, so the host adds its count once the answer is applied.
- A button that is on is the chrome's button teal with its light border. A button that is off is the dimmed teal and grey text, so both read as buttons.
- Each cell has the reference's control tip ([control-tooltips.md](control-tooltips.md)).
- What the groups do is in [AI tools](../ai-tools.md).

## Inputs and Responses

### Mouse

- Pressing a count switches that group. The cell changes at once and the host gets the groups that are on and the state of Events.
- The host applies a change to every commander that a model leads, from each one's next consultation. A consultation that is running goes on with the groups it began with, and nothing is cancelled. A seat that gets its model later uses the groups too.
- Events on means a commander is consulted when something happened (`ConsultMode.Events`), and Events off means every turn (`EveryTurn`). Precomputation also sets whether precomputed answers replace the assessment and estimation tools.

### Keyboard

- None.

### Other

- All groups and Events start on, and none is locked.
- A model without tool support leaves the cells as they are, and the activity log says once for each such seat that it plans without tools.

## States

- Group on: the button is pressed.
- Group off: the button is not pressed.

## Invariants

- The number is a use count. On and off are the pressed state.
- Turning a group off never clears the orders a player has queued.
- The choice of a model never changes a cell.

## Strategic and Tactical Differences

Strategic only. In the reference the same section serves both theaters, and a strategic and a tactical consultation each start their own total at zero.

## Several Humans

The section shows in a solo match and for an observer of this computer's own match. The change applies to the whole match, for every model-led seat. In a match between computers nobody sees it, the host player included, because the commanders cannot be changed there yet ([../multiplayer-v1.md](../multiplayer-v1.md), Not Built Yet).

## Related Documents

- [console.md](console.md)
- [opponent-tab-commander.md](opponent-tab-commander.md)
- [ai-activity-log.md](ai-activity-log.md)
- [control-tooltips.md](control-tooltips.md)
- [../hybrid-ai.md](../hybrid-ai.md)

## Known Deviations

- **The reference applies a change to the next planning of a commander pool.** The host here applies it to each seat's next consultation, and keeps the groups for a seat that gets its model later.
- **Events does not refresh Ready.** The reference refreshes Ready's enabled state when Events changes. Here Ready follows the host's own count of the commanders that are still planning.
- **No tactical consults.** The tab has one total, and a tactical consultation adds none.

## Open Questions

None.

## Code Entry Points

`ToolGroupsModel`, `ToolCell` and `ToolGroupTips` in `AgentWars.Presentation/Commanders`. `ToolGroupsView` and `CommandersTab` in `AgentWars.Godot/Chrome`, and `MatchCommanders` in `AgentWars.Godot/Play`. `CommanderControls.ChangeTools`, `CommanderRoster.ChangeTools` and `ModelCommander.Use` in the host and the core.
