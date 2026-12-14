# Information and Decision Model

What an AI commander has to decide each turn, what it may know when it decides, and which section of the prompt carries each fact. The model is a language model with a few tool rounds, so the builders carry the facts it would otherwise have to fetch, and they carry them in the form it has to answer in.

## 1. The Commander's Jobs

Each consultation asks the commander for one reply that does the following jobs. Each job names the part of the response envelope that answers it.

| Job | Answered in | What the prompt gives it |
| --- | --- | --- |
| Pick what to do with each unit this turn | `orders`, standing order actions | Unit Status and Threats, Best Options This Turn, Units Without Standing Orders |
| Fire, strike and launch | `orders`, `airStrikes`, `missileLaunches` | Best Options rows with their odds, Air Operations Status, Missile Forces |
| Move between places by sea and air | `ferryOrders`, `airDrops`, embark and disembark orders | Naval Transport Status, Air Operations Status |
| Spend the treasury | `productionOrders` | Production Status, Mercenaries, the treasury bullets |
| Aim the campaign | `campaignTarget`, `posture`, `operations` | Campaign Objective, Posture, Active Operations |
| Decide whom to spare | `holdAutomaticFireAgainst` | Messages or Side Records, the held-fire paragraph |
| Keep or break an agreement | `agreementDecisions` | Messages: the agreements, the losses since each began and the hexes shared with a pact partner |
| Keep a plan across turns | `strategy`, `memoryUpdates`, `callbacks` | Your Strategic Memory, Active Callbacks, Recent Turn Notes |
| Talk to its own people | `propaganda` | Broadcasts |

## 2. The Visibility Contract

`CommanderView` is the source of facts for a prompt, with the few exceptions that [hybrid-ai.md](../hybrid-ai.md), What a Model Can Never See, lists. It holds the seat's own units, the units of other sides that the seat sees, the hexes the seat has explored, the contacts that are new since the last consultation, and the hexes whose intel is stale.

- **Own side:** every fact, including queues, memory, orders and treasury.
- **Other sides:** only what the view shows. A unit that is not visible is named nowhere, in the roster, in a count, in a table or in a tool answer.
- **Public by design:** each commander's broadcasts, the Standings table, the knockout lines of Scenario Progress and the loss lines that the game counts. Loss lines name units that were destroyed, and a destroyed unit is no longer a hidden one.
- **Addressed to the seat:** the messages it sent or received, with fog on or off.
- **Never shown:** another commander's memory, reasoning, orders or stored plan, its stances and agreements, the messages between two other sides, and the humans' Public channel.

Sections that count enemies use `view.Units`, which is the visible set, and never the full state.

## 3. Information Items

Each item that the prompt carries, with its section and builder. An item that two sections carry is the same value computed once.

| Item | Section | Builder |
| --- | --- | --- |
| Own units: type, hex, order, status | Unit Status and Threats | `UnitAssessments`, `UnitStatusTable` |
| Nearest enemy and threat severity | Unit Status and Threats | `UnitAssessments` |
| What a unit may do this turn | Best Options This Turn | `OptionRows`, `BestOptionsTable` |
| The map around the action | Operational Map | `OperationalMapSection` |
| What needs attention now | Attention Flags | `AttentionFlags`, `StatusInjection` |
| Terrain and passability of enemy hexes | Supplemental Hex Intelligence | `SupplementalHexSection` |
| Losses and who caused them | Recent Turn Notes, Messages or Side Records | `RecentTurnLossLines`, `SideRecordsSection` |
| Messages, stances and agreements | Messages | `OrdersSideSections`, `AgreementLines` |
| Campaign target and who holds it | Campaign Objective | `CampaignObjectiveSection` |
| Posture and which postures fit | Posture | `PostureSection`, `PostureFit` |
| Running operations and offers | Active Operations | `OperationsSection` |
| Queues, priorities and paused queues | Production Status | `ProductionBriefing` |
| Treasury, upkeep and mercenaries | Mercenaries | `MercenariesBriefing`, `TreasuryForecast` |
| Stored notes and triggered reminders | Your Strategic Memory | `StrategicMemorySection` |
| Standing orders and orderless units | Standing Order Status | `StandingOrderStatusSection` |
| Subscribed events | Active Callbacks | `ActiveCallbacksSection` |
| What the other commanders said | Broadcasts | `BroadcastsSection` |
| Progress and danger of knockout | Scenario Progress | `ScenarioProgressSection` |
| Air, missile and sealift state | Air Operations Status, Missile Forces, Naval Transport Status | `AirOperationsSection`, `MissileForcesSection`, `SealiftSection` |
| Enemies in view | Unit Roster | `EnemyRoster` |

## 4. Decision Support Rules

- **Choices come as rows.** A table row that the model may copy into an envelope field is better than a rule it has to apply. Best Options, Campaign Orders, Operation Options and the raise and rehire tables are all copyable.
- **Counts that the game can compute are computed by the game.** The model is not asked to count losses, distances or odds, and the text under the combat records says that its numbers are not a claim by any side.
- **Claims are marked.** A rival's broadcast and another side's message are claims, and each section says so.
- **A cap protects the reader.** The attention flags show five unit bullets, the loss groups of an old turn are capped, and the firing risk table has a row limit, so a large match does not bury the facts that matter.
