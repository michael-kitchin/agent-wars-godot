# AI Commander Prompts

Catalog of what an AI commander's model is told in a strategic consultation: the system message, the lead-in, and the situation message. The C# builders are first authority. These documents describe what they emit. When a heading, a gate or a sentence here disagrees with a builder, the code is right and the document is fixed.

Read this file first, then follow the reading order in section 3.

## 1. Purpose

The documents answer "what does the model see, and why" without making a reader open every builder. They are not a backlog of desired copy. Changing prompt behavior is a code change, and the documents are updated to match.

They record two things:

1. **The information and decision model.** What a commander has to decide each turn, what it may know, and which facts the builders carry.
2. **The assembly.** Section order, headings, include and omit conditions, empty forms and the response shape.

## 2. Authority Order

1. **The engine is first authority for facts.** A range, a cap, a phase order or a legality rule that can be read from a symbol in `AgentWars.Core` is taken from that symbol.
2. **The prompt builders are first authority for wording.** `ConsultPrompt.Build` writes the three messages of a consultation. `SystemPrompt.Build` writes the system message. `BriefingFormatter.Format` writes the Commander's Briefing. The sections after the briefing are written by the section builders that `ConsultPrompt` calls.
3. **The text equals the reference's today.** The core passed its parity gate on December 19, 2026 ([../parity-gate.md](../parity-gate.md)), and until then the text had to equal what the reference at tag `v3.10.3` writes. Now a change of wording is allowed on purpose, in its own change, with the tests that compare it. `ConsultPromptTests` compares all three messages of the 140 consultations in `reference/ai-rules/` character by character. `ExportedTalkSystemPromptTests` and `ExportedTalkSituationTests` do the same for the 106 consultations in `reference/talk-rules/`, which have messages on.
4. **These documents describe that emission.** A sentence here is evidence of what the model is told only as far as it matches the builders.
5. The two example documents are reading copies. They are taken from the scripted matches of the reference's exporter, not from a recorded match, and neither is a contract.

## 3. How to Use This Package

| You want to | Read |
| --- | --- |
| Understand what the model is asked to do | [information-decision-model.md](information-decision-model.md) |
| See section order, headings, include and omit conditions, or the response shape | [assembly-contract.md](assembly-contract.md) |
| See a section, a column or a coaching bullet | [strategic-prompt.md](strategic-prompt.md) |
| See how a configuration, roster or scenario changes the prompt | [variants.md](variants.md) |
| Follow the requests of a consultation: tool rounds, the repair, the retries and the outcome | [consultation-flow.md](consultation-flow.md) |
| See the diplomacy call that comes before the orders: its two texts and its reply | [talk-prompt.md](talk-prompt.md) |
| Read one full strategic situation message | [example-strategic-prompt.md](example-strategic-prompt.md) |
| Read one strategic reply | [example-strategic-response.md](example-strategic-response.md) |

Reading order for a first pass: this file, the information and decision model, the assembly contract, the strategic prompt, the variants, the consultation flow, then the talk prompt. The examples show one full emission.

Two rules the builders enforce:

- **The system prompt owns every rule and heuristic.** The opening message, the repair request and the final orders request say what to do now and what shape to answer in. They never add, weaken or restate a rule. `ConsultationTextTests` checks that no opening message repeats a rule of the system message.
- **Include and omit conditions are binary.** A section is always present, never present, or present under one named condition that the assembler already computes.

## 4. Contents

- [information-decision-model.md](information-decision-model.md): the commander's jobs, the visibility contract and the information items.
- [assembly-contract.md](assembly-contract.md): identity and coordinates, the three messages, heading levels, the include and omit matrix and the response envelope.
- [strategic-prompt.md](strategic-prompt.md): the system message and the situation message section by section.
- [variants.md](variants.md): fog, tool groups, tool calling, roster composition, scenario, game size and message form.
- [consultation-flow.md](consultation-flow.md): the order of the requests, the limits, the repair, the retries and what each outcome leaves behind.
- [talk-prompt.md](talk-prompt.md): the diplomacy call before the orders: system text, situation text and reply.
- [example-strategic-prompt.md](example-strategic-prompt.md): one strategic consultation, formatted for reading.
- [example-strategic-response.md](example-strategic-response.md): one strategic reply, formatted for reading.

## 5. Not Covered Yet

The prompt of a commander in a battle is in [tactical-prompt.md](tactical-prompt.md). The reference package's battle example is not copied.

Read the reference copies at tag `v3.10.3` in `doc/ai-commander-prompts/` of the reference repository for those parts.

Its crosswalk and source inventory are left out for good, because they map the reference's TypeScript source.

## 6. Related Documents

- [combat-rules-v4.md](../combat-rules-v4.md): the mechanics the prompts describe.
- [hybrid-ai.md](../hybrid-ai.md): when a commander is consulted, and what happens to its plan.
- [ai-tools.md](../ai-tools.md): the tools the system message lists.
- [region-vs-region.md](../region-vs-region.md): the scenario, home regions and knockout rules behind Scenario Progress.
