# Living Documentation (`doc/`)

Product, design and mechanics documentation for the Godot port of Agent Wars. This folder starts as a high-level suite and grows into a full living suite, like the reference build's, complete enough to reimplement the game from it.

**Status (December 2026):** early build. The port's solution and a console program exist. The map packs and their loader, the pipelines, the hex geometry, the terrain cover rules, the match state with its opening units, the home loss, knockout and win rules, movement, standing orders, fog of war, control, production, fortifications, credits and mercenaries are ported, and the host plays them for human and AI seats on any map. Combat, air power and weather are ported too, and units fight. Cargo orders and Neutral's transports are ported too. The AI's prompts, tools, replies and consultation loop are ported, and a model can lead an AI seat when the console names one and the environment holds a key. No automated test calls a real model. Tactical battles, messages and agreements are not ported yet. The host writes every match it hosts to a file, but cannot load one yet.

A proof of the 3D map runs in the Godot client: it draws every map as raised terrain from elevation packs, with sample coins, trees and a route, and opens a battle on one hex. It uses made-up units and territory and no host state, and the user has accepted its look, projection (Miller), exaggerations and tile zooms. All 24 maps have elevation packs.

The reference build is the Electron game at **3.10.3**, tag `v3.10.3` of [michael-kitchin/agent-wars](https://github.com/michael-kitchin/agent-wars/tree/v3.10.3). The [development plan](devleopment-plan-godot-v2.md) has three steps: port the core, prove the map alongside it, then build the client and release it. A playable preview, published with the source, comes before the full release. The map check that ends the second step has passed. Milestone G2.1 built the skeleton they start from, G2.2 was the first slice of the core, G3.1 added the match state and the maps, G3.2 added movement, fog and production and moved the host onto the real match, G2.3 built the model calls and the match file, G2.4 built the map proof, and G3.3 added combat, air power and weather.

---

## How to Read `doc/`

| Document | Role | Status |
|---|---|---|
| [game-vision-v3.md](game-vision-v3.md) | Product intent: what the game is, why it is being ported, who it is for, and what success looks like | **Intent.** Adapted from the reference vision v2 |
| [market-fit-v1.md](market-fit-v1.md) | Audiences, comparables, constraints, and the signals that show the port fits | **Intent, with dated claims marked for re-checking.** Based on the reference's March 2026 research |
| [devleopment-plan-godot-v2.md](devleopment-plan-godot-v2.md) | The port's three steps, their milestones and checks, the user's tasks, and open decisions (filename keeps the historical spelling) | **Current plan.** Supersedes the Godot plan v1.1 |
| [architecture-v1.md](architecture-v1.md) | Projects, state ownership, host and protocol, threading, data, map rendering, the AI layer, verification and guardrails | **Target design,** with the solution, the map packs and their loader, hex geometry, the match state, the strategic turn, a host that plays the real match and writes it to a file, the OpenRouter client, the guardrail checks and the map proof built |
| [multiplayer-v1.md](multiplayer-v1.md) | Human and AI seats in one match, the turn with several humans, which reference rules change, and open decisions | **Target design,** with the host, edits, views and knocked-out seats built, and new matches for any mix of seats built in the core |
| [ux-specification.md](ux-specification.md) | What the Godot client shows and how it behaves: modes, the screen inventory against the reference UX suite, and the surfaces for several humans. Mockups are on the [design canvas](https://claude.ai/artifact/UoLC2EPnS21bir6iv816DB), with PNG copies in [.spec/mockups](../.spec/mockups/) | **Draft (G1),** with the December 11, 2026 decisions. Reference element documents apply until port ones exist |
| [combat-rules-v4.md](combat-rules-v4.md) | Combat, movement, production, fog, lift, missiles, economy, win rules and tactical battles | **Current rules,** carried over from the reference with port notes. Reference symbols until parity |
| [hybrid-ai.md](hybrid-ai.md) | How a model leads an AI seat: when it is consulted, what comes back to the host, what it can never see, and the writes and reads | **Current,** without battles, messages and agreements |
| [ai-tools.md](ai-tools.md) | What an AI seat's model can call during a consultation: the tool list, the groups, and what each tool answers | **Current,** for the strategic tools. The tactical battle is left out |
| [ai-commander-prompts/README.md](ai-commander-prompts/README.md) | What the model of an AI commander is told in a strategic consultation, with the reading order and what is not covered yet | **Current,** for the strategic prompt. Battle and message prompts come with G3.7 and G3.6 |
| [ai-commander-prompts/consultation-flow.md](ai-commander-prompts/consultation-flow.md) | The order of the requests of a consultation: tool rounds, the final round, the repair, the retries and the outcome | **Current** |
| [ai-commander-prompts/information-decision-model.md](ai-commander-prompts/information-decision-model.md) | The commander's jobs, the visibility contract and the information items | **Current,** for the strategic prompt. Battle and message prompts come with G3.7 and G3.6 |
| [ai-commander-prompts/assembly-contract.md](ai-commander-prompts/assembly-contract.md) | The three messages, heading levels, include and omit conditions and the response envelope | **Current,** for the strategic prompt. Battle and message prompts come with G3.7 and G3.6 |
| [ai-commander-prompts/strategic-prompt.md](ai-commander-prompts/strategic-prompt.md) | The system message and the situation message section by section, with the builder of each | **Current,** for the strategic prompt. Battle and message prompts come with G3.7 and G3.6 |
| [ai-commander-prompts/variants.md](ai-commander-prompts/variants.md) | How tool groups, fog, roster, scenario and message form change the prompt | **Current,** for the strategic prompt. Battle and message prompts come with G3.7 and G3.6 |
| [ai-commander-prompts/example-strategic-prompt.md](ai-commander-prompts/example-strategic-prompt.md) | One strategic consultation, from the exported data | **Current,** for the strategic prompt. Battle and message prompts come with G3.7 and G3.6 |
| [ai-commander-prompts/example-strategic-response.md](ai-commander-prompts/example-strategic-response.md) | One strategic reply, from the exported data | **Current,** for the strategic prompt. Battle and message prompts come with G3.7 and G3.6 |
| [licensing-and-data-v1.md](licensing-and-data-v1.md) | What the port takes, replaces and must credit, and the checks that enforce it | **Plan.** [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md) grows as dependencies are added. Its check is built (`AgentWars.Guardrails.Tests`) |
| [naming-conventions.md](naming-conventions.md) | How projects, files, namespaces and symbols are named in C#, the role suffixes, the frozen names, and the check that enforces them | **Current.** Enforced by `dotnet test AgentWars.Guardrails.Tests` |
| [terrain-pipeline.md](terrain-pipeline.md) | What the generated map packs hold, the resolutions, the regional packs, the rules for them, and how `GameMapLoader` reads them | **Current** |
| [region-vs-region.md](region-vs-region.md) | The 24 maps with their homes and costs, how a new match is set up (seed, seats, homes, doctrine, unit caps, opening units, birth origins and control) and when it ends | **Current.** Folds in the reference's game size and region summary documents |
| [agent-effectiveness.md](agent-effectiveness.md) | Counts of build-fix loops, runtime-error loops, audit-fix cycles and correction prompts per task, so later milestones have numbers to compare with | **Living record.** Started in G0.2 |

---

## Which Side Wins a Disagreement

- **Rules and mechanics, before the core parity gate (G3):** the reference engine at tag `v3.10.3` is first authority. When a document here disagrees with it, the reference code is right and the document is fixed.
- **Rules and mechanics, after the gate:** the C# engine in this repository is first authority, as `src/` is in the reference.
- **User-visible behavior:** [ux-specification.md](ux-specification.md) is normative. For an element with no document in `ux/` yet, the reference element document applies, as changed by the specification. A mismatch is either a code bug or an intended change, and the change that alters behavior updates the document.
- **Intent:** the game vision states intent. Where it disagrees with the combat rules on a number, the combat rules win.

---

## Growing the Suite

The reference repository's `doc/` folder is the port's primary input. Each reference document gets a counterpart here when the phase that needs it starts. Until then, link to the reference copy at tag `v3.10.3`.

| Reference document | Port counterpart | Created in |
|---|---|---|
| `game-vision-v2.md` | [game-vision-v3.md](game-vision-v3.md) | Done |
| `market-research.md` (dated) | [market-fit-v1.md](market-fit-v1.md) | Done |
| `devleopment-plan-v3.4.md` (historical) | [devleopment-plan-godot-v2.md](devleopment-plan-godot-v2.md) | Done |
| `combat-rules-v3.md` | [combat-rules-v4.md](combat-rules-v4.md) | Done |
| `ux-specification.md` | [ux-specification.md](ux-specification.md), with the screen inventory and the multiplayer surfaces | Draft done (G1) |
| `ux/` (33 element documents) | `ux/`, translated to Godot terms, each one just before its screen is built | G4, and G5 for the three tactical battle documents |
| `ui-style-guide.md` | `ui-style-guide.md` | Start of G4 |
| `naming-conventions.md` and `naming-conventions-contract-v1.md` | [naming-conventions.md](naming-conventions.md), one C# naming contract, checked by `AgentWars.Guardrails.Tests` | Done (G2.2) |
| `terrain-pipeline.md` | [terrain-pipeline.md](terrain-pipeline.md), without the Electron parts | Done (G2.2) |
| `game-size-unit-caps.md`, `region-vs-region.md`, `region-summary-1.md` | [region-vs-region.md](region-vs-region.md), with the caps and the regional map facts folded in | Done (G3.1) |
| `ai-tools.md` | [ai-tools.md](ai-tools.md), without the battle parts | Done (G3.5) |
| `hybrid-ai.md` | [hybrid-ai.md](hybrid-ai.md), without battles, messages and agreements | Done (G3.5) |
| `ai-commander-prompts/` | [ai-commander-prompts/](ai-commander-prompts/README.md), the strategic documents first | Strategic part done (G3.5). Battle prompts G3.7, message prompts G3.6 |
| `commander-messages.md` | Same name, restated for several human seats | G3 |
| `save-files.md`, `match-recording.md`, `match-statistics.md` | Same names, for the host's formats | G3 |
| `how-to-play.md` | `how-to-play.md`. Hosting and joining are added in G6, and running the dedicated host in G8. The preview links to the reference copy instead | G4, after the preview |
| `releasing.md`, `release-notes/` | Same names | G8, starting with the preview (G8.4 and G8.5) |
| `match-video.md` | Only if the video tools move to this repository | When needed |
| `poc-analysis.md` (historical) | None. Read in the reference for context | Not ported |

When a document here replaces a reference link, update the links that point at the reference copy.

---

## How to Write `doc/` Changes

- Edit documents in place. Working specs, execution plans and debugging notes go in `.spec/`, with a `YYYY-MM-DD-` filename prefix.
- Take numbers, names and limits from the code, and name the symbol they come from. Before parity, that is a reference symbol; after, a C# symbol.
- Keep plan identifiers from `.spec/` out of `doc/`. Phase and milestone names from the development plan (G0 to G9) are fine.
- Use one `#` title, nest headings in order without skipping a level, and break paragraphs where the topic changes.
- Match the voice, heading style and table layout of the document you are editing.
