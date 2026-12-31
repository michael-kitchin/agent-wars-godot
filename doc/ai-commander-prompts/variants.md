# Prompt Variants

How the prompt of a strategic consultation changes with the match and the commander. Every variant below is a gate that the assembler already computes, and every one is covered by the 140 exported consultations with messages off, or the 106 with messages on, unless noted. [assembly-contract.md](assembly-contract.md) gives the fixed skeleton.

## 1. Tool Groups and Tool Calling

`ConsultSettings` holds the enabled tool group IDs, whether the briefing is precomputed, whether the answer is held to a schema, whether the situation is joined to the lead-in, and whether the model can call tools.

- **Groups.** `ToolGroups.Registry` has the groups precomputation, planning, assessment, estimation, memory, orders and production. `ToolGroups.NamesForGroups` gives their tool names, and `ToolGroups.FlagsFor` turns the names into the six flags that gate the prompt.
- **Precomputation.** With precomputation on, `ToolGroups.ForConsult` removes the assessment and estimation tools, because the briefing carries their answers. The Unit Status table and the Supplemental Hex Intelligence section are written in either case.
- **Step losses.** With the option on, the rules hold the step losses and attrition paragraphs, Unit Status has a `Strength` column, the rows of `assess_unit` and `assess_hex` about units in view carry `hitsLeft` and `hits`, and `estimate_combat` counts hits left. A battle does the same for sub-units: Unit Status has the `Strength` column, the enemy roster reads `(armor, 2/3)`, and `assess_unit` and `estimate_combat` use each sub-unit's hits left. The rules also hold the rank paragraph, Unit Status has a `Rank` column and `assess_unit` gives `rank` for the commander's own units. Nothing else of a unit's record, and nothing of an enemy's, is ever sent. With the option off, every prompt and answer is unchanged. A rule of the port.
- **No tool calling.** A model that cannot call tools gets no tool at all, so every flag is off. The system message says `No tools available.`, and the briefing drops the sections of the groups that are off: standing orders, memory and production. Some commanders of the exported matches are in this case.
- **Orders off.** Without the orders group there is no standing order status, campaign, posture or operation section, and the movement rule says an explicit move that is too far is dropped.
- **Production off.** Without the production group there is no production section, no production rules and no treasury, hoard or raise bullet. A mercenary that the seat holds still gets the upkeep rule.
- **Memory off.** Without the memory group there is no strategic memory section, and the submit clause tells the model to omit `memoryUpdates`.

## 2. Fog of War

`CommanderView` decides what a seat sees. With fog, units of other sides appear only when a unit of the seat sees them, and the briefing says how old the intel is (`BriefingDistanceCaveat`). Every count of enemy units in a section is a count of visible units: the narrative, the unit roster, the air and missile counts and the Supplemental Hex Intelligence.

No message names a unit that the view hides. `ConsultPromptTests.NoMessageNamesAUnitTheViewHides` checks the situation messages of every exported consultation with fog.

## 3. Roster Composition

- **Air units.** `## Air Units`, `## Air Operations Status` and the air actions of the envelope appear when the seat owns an air unit.
- **Naval units.** `## Naval Transport Status` and the naval hints of the tool lines appear when the seat owns a naval unit, and `## Naval Units` also when it can build one.
- **Missiles.** `## Missile Forces` and `missileLaunches` appear when the seat owns a missile, and `## Missiles` also when it can build one.
- **Mercenaries.** A mercenary adds a note to `## Sides`. The Mercenaries section appears when production is on, or when the seat holds a mercenary.
- **Neutral.** A Neutral row is added to `## Sides` and a Neutral group to the enemy line when a Neutral unit is visible.

## 4. Scenario and Sides

The scenario is always `region_vs_region`. The number of sides changes the `## Sides` table, the win paths, the Scenario Progress lines (one control line and one knockout line for each other side) and the standings. A side that is knocked out keeps its row in `## Sides`, with its knockout turn, and leaves the other lists: the enemy line, Side Records and Broadcasts.

The commander's doctrine changes the coaching text (`DoctrineText`).

## 5. Game Size and Calendar

The game size sets the unit caps that the production rules quote (`UnitCaps`). The map picks the calendar: the global map counts months, and a region counts weeks. `GameDateLabel.ForTurn` writes the date after the turn number.

## 6. Message Form

- **Two user messages or one.** The default is a lead-in and a situation. `ConsultSettings.JoinSituation` joins them for models that need one user message.
- **Structured output.** `ConsultSettings.StructuredOutputs` is true when the model's reply is held to the JSON schema. Without it the system message tells the model `Submit your final JSON only`.
- **Tool-limit warning.** One consultation after a commander ran out of tool rounds, the situation carries a warning, and then the mark is cleared.

## 7. Messages Off, One Human and Several

The match options and the humans still playing decide whom a commander may exchange messages with (`DiplomacyGates.Mode`):

- **AI messages on.** The `## Messages` section covers every other side.
- **AI messages off, with an active human.** The section holds only the threads with the humans, offers no agreement, and its intro names them: "the only side you exchange messages with" for exactly one, "the only sides" for several. [talk-prompt.md](talk-prompt.md) has the same difference in the talk call. The wording for several is the port's own, and no exported prompt covers it.
- **AI messages off, with no active human.** There is no `## Messages` section and no rule about messages. `## Side Records` takes its place, with the held-fire paragraph when the seat holds fire against a side. `ConsultSettings.Messages` set to false gives the same prompt, and only tests set it.

The prompt of a commander in a battle differs in its own ways, which [tactical-prompt.md](tactical-prompt.md) lists. It omits Production, Mercenaries, Holding Fire, the strategic missile rules, the standing orders and the memory sections, and shows both sides' sub-units in full.
