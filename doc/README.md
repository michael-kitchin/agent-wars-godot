# Living Documentation (`doc/`)

Product, design and mechanics documentation for the Godot port of Agent Wars. This folder starts as a high-level suite and grows into a full living suite, like the reference build's, complete enough to reimplement the game from it.

**Status (December 2026):** early build. The port's solution and a console program exist. The map packs and their loader, the pipelines, the hex geometry, the terrain cover rules, the match state with its opening units, the home loss, knockout and win rules, movement, standing orders, fog of war, control, production, fortifications, credits and mercenaries are ported, and the host plays them for human and AI seats on any map. Combat, air power and weather are ported too, and units fight. Cargo orders and Neutral's transports are ported too. The AI's own order rules and tactical battles are not ported. The host writes every match it hosts to a file, but cannot load one yet. The OpenRouter client is built, but no AI seat calls a model yet.

The Godot client opens on a new-game screen and plays a match: it starts a host in its own process, draws the map as raised terrain with territory, fog, unit coins, marks and a minimap from the seat's view, lets a human give every kind of order that it offers except loading and boarding, plays each resolved turn back with its dice, and can observe an all-AI match, one turn at a time or by itself. A knocked-out seat and the end of a match have their own dialogs. Scripted commanders play the AI seats, and the interface is being brought to the reference's look. The client also keeps a proof of the 3D map, which draws every map from elevation packs with sample coins, trees and a route and can open a battle on one hex. The user has accepted the map's look, projection (Miller), exaggerations and tile zooms. All 24 maps have elevation packs.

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
| [ux-specification.md](ux-specification.md) | What the Godot client shows and how it behaves: modes, the screen inventory against the reference UX suite, and the surfaces for several humans. Mockups are on the [design canvas](https://claude.ai/artifact/UoLC2EPnS21bir6iv816DB), with PNG copies in [.spec/mockups](../.spec/mockups/) | **Draft (G1),** with the decisions up to December 13, 2026, including the rule that the interface matches the reference's. Reference element documents apply until port ones exist |
| [ui-style-guide.md](ui-style-guide.md) | Interface colors, type and sizes from the reference, the six seat colors, the numbered seat flag against the origin flag, and how the chrome is built in Godot | **Written for G4.1, being built** |
| [ux/modes-and-transitions.md](ux/modes-and-transitions.md) | The modes of the client after G4.1 and how a match moves between them | **Written for G4.1, being built** |
| [ux/selection-model.md](ux/selection-model.md) | What a seat can select, and what clears or keeps the selection | **Written for G4.1, being built** |
| [ux/input-map.md](ux/input-map.md) | Mouse and keyboard bindings, with Escape's order | **Written for G4.1, being built** |
| [ux/order-lifecycle.md](ux/order-lifecycle.md) | How orders are drafted, previewed, committed and cancelled | **Written for G4.1, being built** |
| [ux/notifications-and-feedback.md](ux/notifications-and-feedback.md) | The feedback channels, and which exist | **Written for G4.1, being built** |
| [ux/map-surface.md](ux/map-surface.md) | The 3D map, its camera, and what it draws from a view | **Written for G4.1, being built** |
| [ux/map-overlays.md](ux/map-overlays.md) | Order lines, reach outlines and the marks of a resolved turn | **Written for G4.1, being built** |
| [ux/minimap.md](ux/minimap.md) | The top-down picture with the camera outline, and the map-mode tabs | **Written for G4.1, being built** |
| [ux/resolution-playback.md](ux/resolution-playback.md) | The stages and dice of a resolved turn, and what an unseen part shows | **Written for G4.1, being built** |
| [ux/stack-callout.md](ux/stack-callout.md) | The list of units in a hex, with origin flags | **Written for G4.1, being built** |
| [ux/selection-panel.md](ux/selection-panel.md) | The panel for the selected units, their orders and the aim buttons | **Written for G4.1, being built** |
| [ux/console.md](ux/console.md) | The docked console, its rail and footer | **Written for G4.1, being built** |
| [ux/console-command-bar.md](ux/console-command-bar.md) | Ready and its states, the aim buttons | **Written for G4.1, being built** |
| [ux/orders-tab.md](ux/orders-tab.md) | The four groups of queued orders | **Written for G4.1, being built** |
| [ux/top-bar.md](ux/top-bar.md) | Seat chips, View as, the date and Settings | **Written for G4.1, being built** |
| [ux/new-game-dialog.md](ux/new-game-dialog.md) | Map, sides, homes, Observe and Start | **Written for G4.1, being built** |
| [combat-rules-v4.md](combat-rules-v4.md) | Combat, movement, production, fog, lift, missiles, economy, win rules and tactical battles | **Current rules,** carried over from the reference with port notes. Reference symbols until parity |
| [licensing-and-data-v1.md](licensing-and-data-v1.md) | What the port takes, replaces and must credit, and the checks that enforce it | **Plan.** [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md) grows as dependencies are added. Its check is built (`AgentWars.Guardrails.Tests`) |
| [naming-conventions.md](naming-conventions.md) | How projects, files, namespaces and symbols are named in C#, the role suffixes, the frozen names, and the check that enforces them | **Current.** Enforced by `dotnet test AgentWars.Guardrails.Tests` |
| [terrain-pipeline.md](terrain-pipeline.md) | What the generated map packs hold, the resolutions, the regional packs, the rules for them, and how `GameMapLoader` reads them | **Current** |
| [region-vs-region.md](region-vs-region.md) | The 24 maps with their homes and costs, how a new match is set up (seed, seats, homes, doctrine, unit caps, opening units, birth origins and control) and when it ends | **Current.** Folds in the reference's game size and region summary documents |
| [agent-effectiveness.md](agent-effectiveness.md) | Counts of build-fix loops, runtime-error loops, audit-fix cycles and correction prompts per task, so later milestones have numbers to compare with | **Living record.** Started in G0.2 |

---

## Which Side Wins a Disagreement

- **Rules and mechanics, before the core parity gate (G3):** the reference engine at tag `v3.10.3` is first authority. When a document here disagrees with it, the reference code is right and the document is fixed.
- **Rules and mechanics, after the gate:** the C# engine in this repository is first authority, as `src/` is in the reference.
- **User-visible behavior and look:** [ux-specification.md](ux-specification.md) is normative. Its section The Interface Matches the Reference orders the sources: the user's decisions, then the reference, then the mockups for what the reference lacks. A document that departs from the reference without a listed reason is itself wrong. For an element with no document in `ux/` yet, the reference element document applies, as changed by the specification. A mismatch is either a code bug or an intended change, and the change that alters behavior updates the document.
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
| `ux/` (33 element documents) | `ux/`, translated to Godot terms, each one just before its screen is built. The five cross-cutting ones are written (G4.1) | G4, and G5 for the three tactical battle documents |
| `ui-style-guide.md` | [ui-style-guide.md](ui-style-guide.md) | Written for G4.1 |
| `naming-conventions.md` and `naming-conventions-contract-v1.md` | [naming-conventions.md](naming-conventions.md), one C# naming contract, checked by `AgentWars.Guardrails.Tests` | Done (G2.2) |
| `terrain-pipeline.md` | [terrain-pipeline.md](terrain-pipeline.md), without the Electron parts | Done (G2.2) |
| `game-size-unit-caps.md`, `region-vs-region.md`, `region-summary-1.md` | [region-vs-region.md](region-vs-region.md), with the caps and the regional map facts folded in | Done (G3.1) |
| `hybrid-ai.md`, `ai-tools.md`, `ai-commander-prompts/` | Same names | G3 |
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
