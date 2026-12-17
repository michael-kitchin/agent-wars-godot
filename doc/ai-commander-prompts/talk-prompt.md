# Talk Prompt

The diplomacy call one commander receives before its orders consult. If this file disagrees with the builders, the builders win.

The call is one chat completion with a system message and one user message. It has no tools and no repair. `TalkRequest` makes it. The orders conversation in [consultation-flow.md](consultation-flow.md) starts after the wave's talk calls have finished. [../commander-messages.md](../commander-messages.md) says who may write to whom and when the talk runs.

The reference copy at tag `v3.10.3` also describes the battle form of this prompt. The battle form is described in [tactical-prompt.md](tactical-prompt.md) and in [../commander-messages.md](../commander-messages.md), and the sections below are the turn form.

## What the Builders Are

| Part | Builder |
|---|---|
| What the prompt needs | `TalkPromptReader.Read` returns a `TalkPromptRead`: the `TalkPromptInput`, the seats the commander may address, and their codes |
| The system message | `TalkSystemText.Build` |
| The user message | `TalkPromptText.Situation` |
| The reply | `TalkReplyParser` reads it into a `ParsedTalkReply`. `TalkReplySchema` is the schema of a model that supports structured output |

`TalkPromptTests` and the replay of the talk matches compare all 98 prompts that the reference exported (`reference/talk-rules/`) character by character.

## System Text

It says that this step is for diplomacy only, that orders come in a separate step, and that the orders step shows the same messages, and while the match offers an agreement kind, your agreements. It states the character limit (`HumanDrafts.MaxChars`, 280) and the stance words of `Stance`. The stance instruction asks for trust and threat with each stance, each from 0 to `RelationshipScores.Max` (4).

- **Why diplomacy matters.** A block of three bullets follows the first paragraph: only one side can win and diplomacy is one of the commander's ways to be that side, diplomacy serves the war plan, and other commanders judge a commander by what it does as well as by what it says. A fourth bullet points to Standings when the situation has that section.
- **Agreements.** While the match offers a kind, an Agreements block follows the list of what the commander may do. It has ten bullets, or thirteen when the situation has the limits table, and then the automatic-fire bullet.
- **Kinds that are not offered.** When the match offers fewer than five kinds, the list of what the commander may do ends with a bullet that names the deals the match does not allow, and tells the commander not to propose them.
- **No kind offered.** A Holding automatic fire block with the one automatic-fire bullet takes the place of Agreements, and the reply has no `agreements` list.
- **Where messages come from, and how far to trust them.** Two blocks shared with the orders prompt. Every message was written by a commander, each other commander is a human player or another AI model, and a message is a claim, not a fact the game reported.
- **The partners.** With AI messages on, the first bullet of what the commander may do says `Send one short message to each other side.` With AI messages off and exactly one active human, the first bullet names that human: `In this match, that is the only side you can exchange messages with.` With two or more active humans it names each of them in seat order: `Send one short message to each of these sides: ... In this match, those are the only sides you can exchange messages with.`

The reply shape is one JSON object with `messages` and `stances`. A stance entry is `{"toward","stance","trust","threat","reason"}`. While the match offers a kind there is also an `agreements` list whose entry has `id`, `with`, `kind`, `terms`, `zone`, `against`, `endTurn`, `status`, `intent` and `reason`, and the system text tells the model to use the side codes of the Sides table and the hex codes of the orders briefing. Without `NoEntryZone` it asks for no hex codes, and without `JointAction` it sets `against` to `none`.

## Situation Text

Blocks are separated by one blank line. A block is omitted only where this list says so.

1. `# Diplomacy: turn {n}`.
2. `## Sides`, a table with the columns Side, Code, Status and Your stance, and a Record column when any side has a record. The commander's row is first and labelled `(you)`. Status is `Active` or `Out since turn N`. A stored stance prints `{stance} (trust {t}, threat {h}): {reason}`, with `not reported` for a score never reported, and a side with none prints `not set`. The scores are this commander's own. A Record cell is the count of losses from the turn notes, as in the orders prompt.
3. `## Standings`, directly after the Sides table: the sides still in the match ranked by their city hexes, with when the match ends and who would win now. It is left out when the seat has no knockout status.
4. `## Your agreements`, while the match offers a kind. `AgreementLines` prints the commander's own agreements, or `- None.`. A closed agreement stays listed for 2 turns (`AgreementLimits.RecentlyClosedTurns`). Each open agreement is followed by the losses both ways since it began (`AgreementEvidence`), and a decision the commander recorded shows as `Your decision on turn {n}: keep` or `break`.
   - `### Agreement limits` ends the section (`AgreementLimitText`): how many other sides are in the match, a table of each kind with the sides allowed, held and free, an `At their limit now:` paragraph, and how the commander replaces a held agreement.
   - `### Not recorded in your last diplomacy step` follows when a limit of a kind left an entry out of the latest reply (`AgreementLimitNotes`).
5. `## Holding automatic fire`, only while the commander's `holdAutomaticFireAgainst` list is not empty (`HoldFireText`).
6. `## Your last plan`: the newest strategy line, or `(none yet)`.
7. `## Recent Turn Notes`, omitted when empty.
8. `## Broadcasts`, directly before Messages, when any commander wrote propaganda: `### Yours`, then one subsection for each other AI seat still in the match.
9. `## Messages` with one thread for each side the commander may exchange messages with (`TalkSides.Threads`). A thread heading is `### With {label} ({code})`, with ` (out of the match)` for a side that left. A line is `- Turn {n}, they said: "{text}"` or `- Turn {n}, you said: "{text}"`, with ` (new)` for an unread message to this commander. A thread keeps the newest 8 lines (`TalkSides.ThreadPromptLines`), and an empty one prints `- No messages yet.`

A commander reads only the lines it sent or received. Public is not in a prompt, and neither are the drafts of a human or another commander's stances, agreements, reasons and intents. `ManySidesDiplomacyTests` changes each of those and proves that no prompt changes.

## Reply

`TalkReplyParser` reads the JSON object in the reply text, including one wrapped in a markdown fence. It drops an entry and counts it, without naming the rule, when:

- the side does not resolve, or is the commander's own, or is a side the mode does not let it address;
- a message is empty after cleaning, or repeats a recipient (the first message to a recipient is kept);
- a stance is not one of the five words, or repeats a side (the first is kept);
- an agreement entry has a bad id, a kind, status or intent outside its list, empty terms, an `endTurn` that is not an integer, a repeated positive id, a `JointAction` without a valid third side, or a `NoEntryZone` with no hex code.

A stance with an empty reason is kept, and a trust or threat that is missing or outside 0 to 4 is stored as null. Text that is not an object is ignored, and there is no second call. `TalkResults.Store` applies the limits per kind, which are in [../commander-messages.md](../commander-messages.md).

## Differences From the Reference

- **Several humans.** The partner wording is the reference's for one active human and a plural form for several.
- **The battle form** writes to the opposing side only, shows the seat's agreements with it for reference, and the game's count of the last beat's attack shots (`BattleTalk`). It has no agreement part of its own.
- **No step events.** The reference's talk steps evaluate events. No talk prompt reads what they change, and the 98 prompts are equal without them.
