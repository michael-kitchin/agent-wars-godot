# Shared Assembly Contract

Rules for how a strategic consultation's messages are put together: how cells and units are named, the three messages and their order, how heading levels and long lines are handled, which sections appear when, and the response envelope.

Section detail is in [strategic-prompt.md](strategic-prompt.md). Gate-by-gate behavior is in [variants.md](variants.md).

**The system message owns every rule and heuristic.** No other message may add, weaken or restate a rule in different words.

## 1. Identity and Coordinates

1. **Cells are briefing hex codes.** Every cell the model reads or writes is a two-character code from the letters and digits. `MapCodes` makes the codes of one match: `CommanderView.Codes` turns a `HexCell` into its code and back. A code the model writes must have appeared in the operational map or in a table of the same prompt, and the prompt says so.
2. **Raw geometry is never an order value.** An H3 index or a latitude and longitude pair appears in no order field, and the prompt says so.
3. **Units are addressed by unit ID.** The ID is `UnitId.ToString()`, such as `a3-i1`: the side code, the type letter and the ordinal. A display name is never an addressable handle.
4. **Enemy units are legal target values.** `targetUnitId` takes the ID of an enemy unit the seat can see.
5. **Tool answers obey the same rules.** A cell in a tool answer is a briefing code, except for one field of `query_orders` ([ai-tools.md](../ai-tools.md), Memory, Orders and Production), and no tool answer carries a unit the view hides.

## 2. The Three Messages

`ConsultPrompt.Build(workspace, settings)` returns a `ConsultMessages` value: the system message, the user messages, the tool names and the tool flags.

| # | Message | Written by |
| --- | --- | --- |
| 1 | The system message: rules, tools, guidance and the response format | `SystemPrompt.Build` |
| 2 | The lead-in `The current situation is in the next message.` | `ConsultPrompt.SituationLeadIn` |
| 3 | The situation message: the clock, the briefing, the side sections and the roster | `ConsultPrompt` and the builders it calls |

When `ConsultSettings.JoinSituation` is true, messages 2 and 3 are one message: the lead-in, a line feed, and the situation.

Building the situation message also changes the match: it reads the seat's tool-limit mark and clears it through the workspace, once for each consultation. When the previous consultation ran out of tool rounds before it submitted orders, and planning or orders tools are on, the situation message carries a warning that names the limit, `ConsultSettings.MaxToolRounds`.

## 3. The System Message

Logical order. Quoted headings are exact. Rows without a quote are prose.

| # | Block | Condition |
| --- | --- | --- |
| 1 | `# Your Command`, the win reminder, the scenario objective, `## Sides` and `# Coordinates` | always |
| 2 | `# Rules` and its subsections, from `## Combat` to `## Rule Lookup` | each subsection when its gate in `RuleTextGates` holds |
| 3 | `# Strategic Context` with `## Campaign`, `## Operations` and `## Postures` | the campaign and operation parts when orders are on |
| 4 | `# Reading the Briefing` and its subsections | the subsections whose gates hold |
| 5 | `# Available Tools` and `## How to Use These Tools Effectively` | always. With no tool it says `No tools available.` |
| 6 | `# Orders Guidance` and its subsections | when any coaching bullet applies |
| 7 | `# Response Format` and `## Example Response` | always, last |

## 4. The Situation Message

| # | Block | Condition |
| --- | --- | --- |
| 1 | `# Current Situation`, then `Current turn: N, date: D, phase: P.` | always |
| 2 | The tool-limit warning | the mark was set, and planning or orders tools are on |
| 3 | `# Commander's Briefing` with its sections | always. See [strategic-prompt.md](strategic-prompt.md) |
| 4 | `## Broadcasts` | when any commander has written a broadcast |
| 5 | `## Messages`, or `## Side Records` when nobody can exchange messages | Messages when a thread, stance, record, agreement, pact contact or held-fire list exists. Side Records when a record or a held-fire list exists |
| 6 | `## Scenario Progress` | always |
| 7 | `## Air Operations Status`, `## Missile Forces`, `## Mercenaries`, `## Naval Transport Status` | each when its builder returns text |
| 8 | `## Unit Roster`, the enemy line and the opening request | always |

`ConsultPrompt` shifts blocks 4 to 7 down one level with `HeadingText.ShiftHeadings`, because they sit under the briefing's heading. A block with no text writes nothing, and not even its blank line.

## 5. Heading Levels and Long Lines

- The first heading is level one, and no heading is more than one level deeper than the one before it. Section builders write at the level they would use alone, and the assembler shifts them. `HeadingText.ShiftHeadings` skips lines inside a fence of three backticks.
- `HeadingText.WrapLongProseLines` wraps the system message and the situation message. A prose line longer than `HeadingText.DefaultWrapLimit` is split between sentences, and a list item keeps its indent. Tables, headings, lines that start with a brace and fenced blocks are left alone. Section builders therefore write a long paragraph as one line. A test that compares one section with the exported text wraps it the same way.

## 6. The Response Envelope

The model answers with one JSON object. `EnvelopeContract.GatesFor` decides which fields the seat may use, and `AnswerFormatText.Contract` and `AnswerSchema` write the contract and its JSON schema from the same gates.

- **Required by the schema:** `strategy`, `propaganda` and `orders`, `exitBattle` when a battle offers it, `posture` when standing orders are on, and each of `airStrikes`, `ferryOrders`, `airDrops`, `missileLaunches`, `productionOrders` and `agreementDecisions` whenever it is offered. The reference left these lists optional. On December 28, 2026 the owner made `productionOrders` required, and on December 29, 2026 the other five, so that a model that writes only the required fields still answers about each, with `[]` when nothing should change ([parity-gate.md](../parity-gate.md), Corrected Rules, entries 19 and 20). `holdAutomaticFireAgainst`, `operations`, `memoryUpdates` and `callbacks` stay optional, because filling each has a cost or its `[]` means something: held fire gives up shots, operations retarget, memory churns and `callbacks: []` clears the subscriptions.
- **Always allowed:** `callbacks` and `holdAutomaticFireAgainst`.
- **Present by gate:** the standing order actions in `orders`, `airStrikes`, `ferryOrders`, `airDrops`, `missileLaunches`, `memoryUpdates`, `productionOrders`, `campaignTarget`, `operations`, `posture`, and `agreementDecisions` while agreements are in play.

The opening request names only the fields that the seat's tool flags and units allow, and it asks for each section that the briefing shows: production, campaign orders and operation options. The reference writes it from `OpeningMessageGates`, which `ConsultPrompt` fills from the tool flags and the briefing.

`ReplyReader` reads the reply and `ReplyApplication` applies it ([consultation-flow.md](consultation-flow.md)). [example-strategic-response.md](example-strategic-response.md) shows one.

## 7. Rules That Do Not Relax

- Rules precede data. The system message holds every turn-invariant sentence. The situation message is the clock, the briefing and the numbers of this turn.
- The envelope contract is last in the system message, with its example, because that is what the model must produce.
- One `# Commander's Briefing` exists in a strategic prompt, and it carries the memory, standing order and production sections. Those sections are never written a second time outside it.
- The view decides what a prompt may name. A unit that `CommanderView` hides is named in no message. `ConsultPromptTests.NoMessageNamesAUnitTheViewHides` checks this for every exported consultation with fog.
