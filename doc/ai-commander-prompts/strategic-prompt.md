# Strategic Prompt

The strategic system message and situation message as `ConsultPrompt.Build` emits them, section by section, with the builder behind each. Include and omit conditions are in [assembly-contract.md](assembly-contract.md) and the cases in [variants.md](variants.md). [example-strategic-prompt.md](example-strategic-prompt.md) shows one full emission.

## 1. The System Message

`SystemPrompt.Build(SystemPromptInput)` writes it from the seat's `CommanderView`, the tool names, whether the answer is held to a JSON schema, and whether the host writes a briefing. It reads the seat's units for the gates, so two seats of one match get different text.

### 1.1 Command, Scenario and Sides

- `# Your Command` names the side the model commands, the number of sides and the win reminder (`ScenarioGoalText.WinConditionReminder`).
- `# Scenario Objective (Required)` states the objective for the seat's home region and the enemy homes (`ScenarioGoalText.ScenarioObjective`) and the share of urban cells that knocks a side out. `ScenarioGoalText.RegionalWinPathsBullet` writes the win paths.
- `## Sides` is a table of every side with its code, home region and knockout turn (`SidesBlock.Build`). It adds a Neutral row when the seat sees a Neutral unit, and a note on mercenaries when any visible unit is one.
- `# Coordinates` explains briefing hex codes.

### 1.2 Rules

`# Rules` holds one subsection for each rule family. A subsection with no paragraph is left out. `RuleTextGates` (written by `SituationGates.For`) decides which paragraphs apply, from the seat's units, what it can build, the bonus settings and whether standing orders are on.

| Subsection | Builder | Gate |
| --- | --- | --- |
| `## Combat`, `## Resolution Order`, `## Movement` | `GameRuleText` | always, with the standing order sentences when orders are on |
| `## Bonuses`, `## Weather`, `## Terrain Cover` | `EnvironmentRuleText`, `TechRuleText` | the bonus and weather settings |
| `## Naval Units`, `## Missiles` | `GameRuleText`, `MissileRuleText` | the seat owns that kind of unit, or can build it |
| `## Air Units` | `AirRuleText` | the seat owns an air unit |
| `## Fortifications` | `FortificationRuleText` | production is on, or the seat controls or has explored a hex that holds a fortification ([combat-rules-v4.md](../combat-rules-v4.md), Reference Bugs Fixed in the Port, item 6) |
| `## Holding Fire` | `GameRuleText.HoldFire` | standing orders are on. `HoldAutomaticFireAgainstRuleText` writes the paragraph of the answer contract |
| `## Production`, `## Mercenaries` | `GameRuleText`, `MercenaryRuleText` | production is on. The upkeep rule alone when production is off and the seat has a mercenary |
| `## Rule Lookup` | `GameRuleText` | the `rules` tool is listed |

### 1.3 Context, Guide, Tools and Guidance

- `# Strategic Context` holds the coaching of `CoachingText` and `StrategicCoachingText`, chosen by `CoachingGates`. `## Campaign` (`CampaignRuleText`), `## Operations` (`OperationRuleText`) and `## Postures` (`PostureRuleText`) follow when orders are on. The commander's doctrine is written by `DoctrineText`.
- While the seat may exchange messages, the same section has a `Messages from other sides:` block (`SideMessageRuleText.Block`): where messages come from, how far to trust one, and that the commander answers them in the diplomacy step and not in its orders. While agreements are in play it adds the three bullets of `DiplomacyRuleText.OrdersBullets`, and the campaign and operation rules say that the engine leaves pact partners alone.
- `# Reading the Briefing` is `BriefingGuideText.Build`. Its subsections are Distances and Intel Age (`BriefingDistanceCaveat`), Map Legend, Best Options Odds, Memory Slots, Air Operations Table and Transport.
- `# Available Tools` lists the tools in `ToolPromptLines.Order`, numbered, with the hints that depend on the seat's naval and air units. `## How to Use These Tools Effectively` follows.
- `# Orders Guidance` holds Winning, Using the Briefing, Standing Orders, Air and Naval Units, Production Queues, Memory and Callbacks, and Messages and Rounds.
- With step losses on, `StrengthRuleText` adds the step losses rule under `## Combat` and, with the weather bonus on, the attrition rule under `## Weather`. `StrengthRuleText.Rank` adds the rank rule under `## Combat`, after the step losses rule. A battle's `## Combat` gets the battle form of the step losses rule. With the option off, neither is there. The numbers come from `UnitStrength`, `StrengthPrices`, `BattleStrength` and `AttritionRules`.
- `# Response Format` is `AnswerFormatText.Contract`, and `## Example Response` is its example, both from the gates of `EnvelopeContract.GatesFor`.

## 2. The Situation Message

### 2.1 Clock and Briefing

`# Current Situation` is followed by `Current turn: N, date: D, phase: P.` The date comes from `GameDateLabel.ForTurn`, which gives a month and year on the monthly calendar and a day on the weekly one.

`BriefingFormatter.Format` writes `# Commander's Briefing` and then these sections in this order. Each is empty and left out, with its blank lines, when its tool group is off or it has nothing to say.

| Section | Builder | Notes |
| --- | --- | --- |
| The narrative paragraph | `StrategicNarrative.Build` | never empty |
| `## Unit Status and Threats` | `UnitStatusTable.Build` | one row for each own unit, with a `Strength` column (hits left and hits, such as `2/3`) when step losses are on, a `Rank` column with the rank of each own unit that is not a missile when step losses are on, and with the strength of a nearest enemy that is in view. `(No AI units)` when none |
| `## Attention Flags` | `AttentionFlags.Build` and `StatusInjection` | see 2.2 |
| `## Operational Map` | `BestOptionsTable.Section` | the map window, then `### Best Options This Turn` when a unit has an option |
| `## Campaign Objective` | `CampaignObjectiveSection.Build` | orders on and a campaign plan |
| `## Posture`, `## Active Operations` | `PostureSection.Build`, `OperationsSection.Build` | orders on. `### Operation Options` when a candidate exists. The options, their enemy counts and the posture lines come from the enemy units the seat sees, and say "in sight" ([combat-rules-v4.md](../combat-rules-v4.md), Reference Bugs Fixed in the Port, item 7) |
| `## Supplemental Hex Intelligence` | `SupplementalHexSection.Build` | one bullet for each hex that holds a visible unit of another side, from the `assess_hex` answer |
| `## Recent Turn Notes` | `RecentTurnNotesSection.Build` | the last ten turns that have a strategy or a loss |
| `## Production Status` | `ProductionBriefing.For` | production on. `ProductionBriefing.EmptySection` when no queue is editable |
| `## Your Strategic Memory` | `StrategicMemorySection.Build` | memory tools on |
| `## Standing Order Status` | `StandingOrderStatusSection.Build` | orders on. `### Units Without Standing Orders`, and `### Campaign Orders` with a plan |
| `## Active Callbacks` | `ActiveCallbacksSection.Build` | always. One row of `—` and `None.` when empty |

### 2.2 Attention Flags

`AttentionFlags.Build` writes at most five unit bullets, or `None.`. `BriefingFormatter` then appends these bullets in order, each one only when it exists, and a first bullet replaces `None.`:

1. Production: hexes with an idle queue (`ProductionAttention.Bullet`).
2. A pointer to paused queues (`PausedProduction.SeeAlso`).
3. Campaign orders to copy (`StatusInjection.CampaignBullet`).
4. A posture bullet (`PostureFit.AttentionBullet`).
5. A missile that can fire (`MissileForcesSection.LaunchAttention`).
6. A mercenary raise the treasury can afford (`MercenaryRaiseAttention.Build`), left out when the run-out bullet shows.
7. The treasury run-out and hoard bullets (`TreasuryForecast.RunOutAttention` and `HoardAttention`).

Bullets 1 to 7 do not count against the five.

### 2.3 Recent Turn Notes

Each block is `Turn N:`, a `- Strategy:` line and loss lines. `RecentTurnLossLines.Build` groups the losses of a turn by victim, side responsible, cause and hex, sorts the groups, and writes one line for each. Own losses come first, other sides next, and losses of unknown owners last. Every block but the latest keeps at most `RecentTurnLossLines.GroupLinesMax` (12) groups, those that involve the reader first, and says how many it dropped. The legend above the blocks explains the wording.

### 2.4 After the Briefing

| Section | Builder | Notes |
| --- | --- | --- |
| `## Broadcasts` | `BroadcastsSection.Build` | the last `BroadcastsSection.PromptLines` (3) broadcasts of the seat and of each other active AI side, with those of its battle beats, by turn and then in the order they were written. `- None yet.` under `### Yours` |
| `## Messages` | `OrdersSideSections.BuildMessages` | while the seat may exchange messages, and there is something to show. See 2.5 |
| `## Side Records` | `SideRecordsSection.Build` | in place of Messages when nobody can exchange messages. One line for each other active side, counted by the game from the loss lines. A paragraph names the sides whose automatic fire the seat holds |
| `## Scenario Progress` | `ScenarioProgressSection.Build` | explored and held land, home region control, the knockout lines and `### Standings` |
| `## Air Operations Status` | `AirOperationsSection.Build` | the seat has an air unit |
| `## Missile Forces` | `MissileForcesSection.Build` | the seat has a missile |
| `## Mercenaries` | `MercenariesBriefing.Build` | Your Mercenaries, Firing Risk, Rehire Candidates and Raise Options, by what applies |
| `## Naval Transport Status` | `SealiftSection.Build` | the seat has a naval unit. Its boardable hexes read each seaport as the seat knows it (`KnownTransportState`, [combat-rules-v4.md](../combat-rules-v4.md), Reference Bugs Fixed in the Port, item 16) |
| `## Unit Roster` | `EnemyRoster.Line` | the visible units of each other active side, then Neutral. `Enemy units (currently observed): none.` when no enemy is in view |

The opening request follows the roster. `ConsultationText.Opening` writes it, and it names a section only when the briefing has it: the Best Options table, a production attention bullet, campaign orders or operation options.

### 2.5 Messages

The section opens with one sentence on whose messages it shows, and then holds these parts in order, each only when it has something to say:

1. One thread for each side that the seat exchanged messages with, of the newest 8 lines. `(new)` marks a line that the seat has not seen in an orders prompt.
2. `Your stances and records:`, with the seat's stance and the game's combat record for each side, or `Your stances:` when there is no record.
3. `Your agreements:`, while agreements are in play, each open one with the losses both ways since it began.
4. The hexes that the seat's units share with a unit of an active pact partner (`PactContactLines`).
5. The paragraph about the sides whose automatic fire the seat holds.

It closes with the reminder that a message is its sender's claim and never an order. [../commander-messages.md](../commander-messages.md) has the rules behind it, and [talk-prompt.md](talk-prompt.md) the call that comes before.
