# Living Documentation (`doc/`)

Product, design and mechanics documentation for the Godot port of Agent Wars. This folder starts as a high-level suite and grows into a full living suite, like the reference build's, complete enough to reimplement the game from it.

**Status (December 2026):** early build. The port's solution and a console program exist. The map packs and their loader, the pipelines, the hex geometry, the terrain cover rules, the match state with its opening units, the home loss, knockout and win rules, movement, standing orders, fog of war, control, production, fortifications, credits and mercenaries are ported, and the host plays them for human and AI seats on any map. Combat, air power and weather are ported too, and units fight. Step losses, a rule of the port that is on by default for a new match, let units take more than one hit, with repair in a city and weather attrition. Cargo orders and Neutral's transports are ported too. The AI's prompts, tools, replies and consultation loop are ported, and a model can lead an AI seat when the console names one and the environment holds a key, or when the player gives the side a key and a model on the new-game screen. No automated test calls a real model. Messages, stances and agreements are ported too: players and AI commanders write to each other, model-led commanders talk before their orders, and they make agreements within limits that the host seat can change. The Godot client shows what the commanders say, and players write to other sides from its chat panel. Tactical battles are ported too, with the talks and truces inside them: the host plays them for human and AI seats, and a model can lead an AI party. An observer of a match between AI sides watches the battles that the host offers on the same tilted map, with a battle header, the force bar, each beat's dice and a result, when the new-game screen or the console turns AI-only battles on. A player fights a battle from the list that Ready offers or from a marker on a contested hex, with every kind of order, its cargo edits, the hex tips, a report of each beat and a summary at the end, and the game then presses Ready for the player. A match with a human seat offers those battles by default, and the game menu's Offer tactical battles switches the list off; a new game on the new-game screen starts with AI-only battles on Default, and a match started with `match=` and `observe=on` turns them on only with `ai-only-battles=`. The host writes every match it hosts to a file, with a history of each step, and loads one: the console's `--load` and the client's `load=` open a saved match and play it on, with a seat turned over to the AI or given back, and the client keeps the newest five automatic saves. The multiplayer lobby also opens a saved match. The game menu's Save game… copies the running match to a file, and Load game…, on the game menu and the new-game screen, opens a saved match in solo play from a list of the newest ones or with Browse…, and a file that Save game… wrote always as a copy. The host player of a match between computers loads one from the game menu too, which ends that match for everyone and opens the saved match in a new lobby. The title screen offers Continue, the newest unfinished saved match, and Load game. P and the game menu's Playback… step back through the turns of the running match, as the seat saw them, and inside a battle through its beats, and replay a finished match from its file on the computer that hosted it.

The Godot client opens on a splash screen while it loads the global map, then on a title screen, leads from it to a new-game screen, and plays a match in its own process. It draws the map as raised terrain from the seat's view, with territory borders, unit pieces, marks and a minimap. A human can give every kind of order, and loads and lands units from the stack callout, sets build queues on the map and hires mercenaries there. Each resolved turn is summed up in a toast and in the Reports tab. The console's Orders, Reports and Command tabs are built, with the commanders' cards and activity log on Command, and its Build and Forces tabs list every build queue and unit of the seat, and its Players tab lists the people of a match between computers and is shown disabled in solo play. The minimap has its tabs, a legend and the weather, tech and production layers. Hovering a hex shows its facts, and the Settings dialog holds the match's options and the player's own settings for this computer. What the AI commanders say shows in a window and is kept in Reports, and the host records every side's statistics each turn. People play one match together over a network: one hosts and opens the lobby, the others join by address, and every seat is a peer, whether a person or an AI commander plays it. The host's New match brings the same people back to a lobby after a match. The charts dialog, on the C key, shows them as line charts with the AI commanders' stances, agreements and postures turn by turn. Each resolved turn plays back with its dice, and an all-AI match can be observed. A finished match shows its result on the new-game screen, with every side's place, status, commander and cost. Scripted commanders play the AI seats that have no model or key, and a side that has both is led by its model. The interface follows the reference's, and each element document in `ux/` lists what still differs and why.

The client also opens recordings of the Electron game and replays them turn by turn on the same map, with the sight lines, the charts and the result and standings of a finished match. It cannot continue an Electron match.

The client also keeps a proof of the 3D map, which draws any of the 24 maps with sample units and can open a battle on one hex. The user has accepted the map's look, projection (Miller), exaggerations and tile zooms.

The reference build is the Electron game at **3.10.3**, tag `v3.10.3` of [michael-kitchin/agent-wars](https://github.com/michael-kitchin/agent-wars/tree/v3.10.3). The [development plan](devleopment-plan-godot-v2.md) has three steps: port the core, prove the map alongside it, then build the client and release it. A playable preview, published with the source, comes before the full release. The map check that ends the second step has passed. The plan says what each milestone built.

---

## How to Read `doc/`

| Document | Role | Status |
|---|---|---|
| [game-vision-v3.md](game-vision-v3.md) | Product intent: what the game is, why it is being ported, who it is for, and what success looks like | **Intent.** Adapted from the reference vision v2 |
| [market-fit-v1.md](market-fit-v1.md) | Audiences, comparables, constraints, and the signals that show the port fits | **Intent, with dated claims marked for re-checking.** Based on the reference's March 2026 research |
| [devleopment-plan-godot-v2.md](devleopment-plan-godot-v2.md) | The port's three steps, their milestones and checks, the user's tasks, and open decisions (filename keeps the historical spelling) | **Current plan.** Supersedes the Godot plan v1.1 |
| [architecture-v1.md](architecture-v1.md) | Projects, state ownership, host and protocol, threading, data, map rendering, the AI layer, verification and guardrails | **Target design,** with the solution, the map packs and their loader, hex geometry, the match state, the strategic turn, a host that plays the real match and writes it to a file, the OpenRouter client, the guardrail checks, the client and its map rendering built |
| [multiplayer-v1.md](multiplayer-v1.md) | Human and AI seats in one match: the turn and its clocks, dropped players, joining, the lobby, dedicated hosts, which reference rules change, and open decisions | **Current.** Built, for any mix of human and AI seats |
| [dedicated-host.md](dedicated-host.md) | How to run the host program with no window and no player: where it is in each download, a first run, keys and the password, letting others in, the log and match files, and the exit codes. Every download holds a copy as `DEDICATED-HOST.md` | **Current.** Built. The macOS steps are untested, because no Mac was available |
| [how-to-play.md](how-to-play.md) | The player's guide, from the new-game screen to the end of a match, in the order of the Electron game's guide, with the port's own sections. The game's How to play entry and Help open it on GitHub. With pictures from `tools/doc_shots` | **Current.** [tools/doc_shots/README.md](../tools/doc_shots/README.md) lists the pictures of the reference's guide that it still lacks, and why |
| [ux-specification.md](ux-specification.md) | What the Godot client shows and how it behaves: modes, the screen inventory against the reference UX suite, and the surfaces for several humans. Mockups are on the [design canvas](https://claude.ai/artifact/UoLC2EPnS21bir6iv816DB), with PNG copies in [.spec/mockups](../.spec/mockups/) | **Target design,** with the decisions up to December 13, 2026. The elements with a document in `ux/` are built, and the reference's documents apply to the others |
| [save-files.md](save-files.md) | The match file: what it holds and leaves out, loading, handing over a seat, automatic saves, and the recorder with its full-detail switch | **Current.** Built. The screens for saving and loading, and the replay of the port's own matches, and the replay of a battle's beats, are built |
| [parity-gate.md](parity-gate.md) | The evidence for each of the six criteria of the core parity gate, its known mismatches and the limits of its comparisons, and how the parity tests compare the rules corrected since | **Passed** on December 19, 2026. The checks run again after the network work merged, on December 21, 2026, are recorded in it, with those that the corrected rules add |
| [ui-style-guide.md](ui-style-guide.md) | Interface colors, type and sizes from the reference, the six seat colors, the numbered seat flag against the origin flag, and how the chrome is built in Godot | **Current.** Built, except what its Known Deviations list |
| [ux/modes-and-transitions.md](ux/modes-and-transitions.md) | The modes of the client and how a match moves between them | **Current.** Built, except what its Known Deviations list |
| [ux/selection-model.md](ux/selection-model.md) | What a seat can select, and what clears or keeps the selection | **Current.** Built, except what its Known Deviations list |
| [ux/input-map.md](ux/input-map.md) | Mouse and keyboard bindings, with Escape's order | **Current.** Built, except what its Known Deviations list |
| [ux/order-lifecycle.md](ux/order-lifecycle.md) | How orders are drafted, previewed, committed and cancelled | **Current.** Built, except what its Known Deviations list |
| [ux/notifications-and-feedback.md](ux/notifications-and-feedback.md) | The feedback channels, and which exist | **Current.** Built, except what its Known Deviations list |
| [ux/chat-panel.md](ux/chat-panel.md) | The panel where a player reads messages and writes one, with its tabs and staged lines | **Current.** Built, except what its Known Deviations list |
| [ux/map-surface.md](ux/map-surface.md) | The 3D map, its camera, and what it draws from a view | **Current.** Built, except what its Known Deviations list |
| [ux/map-overlays.md](ux/map-overlays.md) | Order lines, reach outlines and the marks of a resolved turn | **Current.** Built, except what its Known Deviations list |
| [ux/charts-dialog.md](ux/charts-dialog.md) | The charts dialog: the relationship stacks, the stance, agreement and posture strips, the line charts, legend, tooltip, zoom and keys, in a match and over a recording | **Current.** Built, except what its Known Deviations list |
| [ux/replay-panel.md](ux/replay-panel.md) | The replay of a recording of the Electron game and of the port's own matches: its controls, the sight lines, the result and the files that are refused | **Current.** Built, except what its Known Deviations list. The replay of the port's own matches reads the recorder's history through the host ([save-files.md](save-files.md)) |
| [ux/minimap.md](ux/minimap.md) | The top-down picture with the camera outline, and the map-mode tabs | **Current.** Built, except what its Known Deviations list |
| [ux/build-popup.md](ux/build-popup.md) | The build markers on the map and the queue of one hex | **Current.** Built, except what its Known Deviations list |
| [ux/multi-hex-build-popup.md](ux/multi-hex-build-popup.md) | One template queue written to several build hexes | **Current.** Built, except what its Known Deviations list |
| [ux/terrain-legend.md](ux/terrain-legend.md) | The key to the map's colors that the minimap's Legend tab opens | **Current.** Built, except what its Known Deviations list |
| [ux/resolution-playback.md](ux/resolution-playback.md) | The stages and dice of a resolved turn, and what an unseen part shows | **Current.** Built, except what its Known Deviations list |
| [ux/stack-callout.md](ux/stack-callout.md) | The list of units in a hex, with origin flags and damage marks, and the unit tip with its service record | **Current.** Built, except what its Known Deviations list |
| [ux/selection-panel.md](ux/selection-panel.md) | The panel for the selected units, their orders and the aim buttons | **Current.** Built, except what its Known Deviations list |
| [ux/title-screen.md](ux/title-screen.md) | The screen the client opens on | **Current.** Built, except what its Known Deviations list |
| [ux/join-screen.md](ux/join-screen.md) | The screen where a player types a host's address and joins, with the recent games | **Current.** Built, except what its Known Deviations list |
| [ux/players-tab.md](ux/players-tab.md) | The console tab that lists who is in a match between computers, with the host's seat controls and the drop dialog | **Current.** Built, except what its Known Deviations list |
| [ux/match-banners.md](ux/match-banners.md) | The strip of notices at the top of the map, the clock pill and the words for every way a connection ends | **Current.** Built, except what its Known Deviations list |
| [ux/network-lobby.md](ux/network-lobby.md) | The room where players who joined a host take seats and homes, chat and wait for the start | **Current.** Built for guests, for a hosting player and for a saved match, except what its Known Deviations list |
| [ux/game-menu.md](ux/game-menu.md) | The menu under the top bar's button and the questions that guard leaving | **Current.** Built, except what its Known Deviations list |
| [ux/save-and-load.md](ux/save-and-load.md) | Saving a match to a file the player names, and opening one again | **Current.** Save game…, Load game… and Continue are built. A saved match is replayed by loading it and pressing P |
| [ux/console.md](ux/console.md) | The docked console, its rail and footer | **Current.** Built, except what its Known Deviations list |
| [ux/console-command-bar.md](ux/console-command-bar.md) | Ready and its states, the aim buttons | **Current.** Built, except what its Known Deviations list |
| [ux/reports-tab.md](ux/reports-tab.md) | The turn reports and notices of a match, and the toasts they come from | **Current.** Built, except what its Known Deviations list |
| [ux/opponent-tab-commander.md](ux/opponent-tab-commander.md) | Commander Popover: the Commanders tab with Start or Stop and its cards, and the popover with a commander's nickname, key, model and doctrine | **Current.** Built, except what its Known Deviations list |
| [ux/opponent-tab-tool-groups.md](ux/opponent-tab-tool-groups.md) | The tool group cells of the Commanders tab and the rule for when commanders are consulted | **Current.** Built, except what its Known Deviations list |
| [ux/ai-activity-log.md](ux/ai-activity-log.md) | The log of the commanders' consultations at the bottom of the Commanders tab | **Current.** Built, except what its Known Deviations list |
| [ux/forces-tab.md](ux/forces-tab.md) | The seat's order of battle, with statuses and Next idle unit | **Current.** Built, except what its Known Deviations list |
| [ux/build-tab.md](ux/build-tab.md) | Every build queue of the seat, with summary, filters and cards | **Current.** Built, except what its Known Deviations list |
| [ux/orders-tab.md](ux/orders-tab.md) | The four groups of queued orders | **Current.** Built, except what its Known Deviations list |
| [ux/top-bar.md](ux/top-bar.md) | Seat chips, View as, the date and Settings, and the battle header | **Current.** Built, except what its Known Deviations list |
| [ux/tactical-battle-controls.md](ux/tactical-battle-controls.md) | Exit Battle, a player's orders, Ready and result in a battle, and the battle's result window | **Current.** Built for an observer, for a player who fights and for a player who watches |
| [ux/tactical-battles-list.md](ux/tactical-battles-list.md) | The Fight or Ignore list that a battle offer opens | **Current.** Built, except what its Known Deviations list |
| [ux/tactical-entry-markers.md](ux/tactical-entry-markers.md) | The magnifier markers that start a battle in planning | **Current.** Built, except what its Known Deviations list |
| [ux/hex-tooltips.md](ux/hex-tooltips.md) | The tooltip that follows a hovered hex | **Current.** The hex tooltip is built, and the order-feedback tips are not. See its Known Deviations |
| [ux/control-tooltips.md](ux/control-tooltips.md) | The tip on every control: timing, placement and sentences | **Current.** Built for the controls that exist, except what its Known Deviations list |
| [ux/settings.md](ux/settings.md) | Settings: the options of the match on its Match tab, and the camera, sound and display choices of the Settings tab | **Current.** Built, except what its Known Deviations list |
| [ux/new-game-dialog.md](ux/new-game-dialog.md) | Map, sides, homes, Observe and Start | **Current.** Built, except what its Known Deviations list |
| [match-statistics.md](match-statistics.md) | What the host records about every side at the match start and after each turn, and what each number is | **Current,** without tactical steps |
| [combat-rules-v4.md](combat-rules-v4.md) | Combat, movement, production, fog, lift, missiles, economy, win rules, tactical battles, and the service record and ranks | **Current rules,** carried over from the reference with port notes, the record of the reference bugs fixed in the port and the list of open ones. The C# engine is first authority. Numbers name a C# symbol where one has replaced the reference's |
| [hybrid-ai.md](hybrid-ai.md) | How a model leads an AI seat: when it is consulted, what comes back to the host, what it can never see, and the writes and reads | **Current** |
| [ai-tools.md](ai-tools.md) | What an AI seat's model can call during a consultation: the tool list, the groups, and what each tool answers | **Current,** with the tools of a battle |
| [commander-messages.md](commander-messages.md) | What one seat can say to another, stances, agreements and their limits, the talk round, propaganda, the eight options, delivery and what the match file keeps | **Current,** with battle talk |
| [ai-commander-prompts/README.md](ai-commander-prompts/README.md) | What the model of an AI commander is told in a strategic consultation, with the reading order and what is not covered yet | **Current,** for the strategic prompt. The battle prompt is in [ai-commander-prompts/tactical-prompt.md](ai-commander-prompts/tactical-prompt.md) |
| [ai-commander-prompts/consultation-flow.md](ai-commander-prompts/consultation-flow.md) | The order of the requests of a consultation: tool rounds, the final round, the repair, the retries and the outcome | **Current** |
| [ai-commander-prompts/talk-prompt.md](ai-commander-prompts/talk-prompt.md) | The diplomacy call before the orders: the system text, the situation text and the reply | **Current,** with the battle form |
| [ai-commander-prompts/information-decision-model.md](ai-commander-prompts/information-decision-model.md) | The commander's jobs, the visibility contract and the information items | **Current,** for the strategic prompt. The battle prompt is in [ai-commander-prompts/tactical-prompt.md](ai-commander-prompts/tactical-prompt.md) |
| [ai-commander-prompts/assembly-contract.md](ai-commander-prompts/assembly-contract.md) | The three messages, heading levels, include and omit conditions and the response envelope | **Current,** for the strategic prompt. The battle prompt is in [ai-commander-prompts/tactical-prompt.md](ai-commander-prompts/tactical-prompt.md) |
| [ai-commander-prompts/strategic-prompt.md](ai-commander-prompts/strategic-prompt.md) | The system message and the situation message section by section, with the builder of each | **Current,** for the strategic prompt. The battle prompt is in [ai-commander-prompts/tactical-prompt.md](ai-commander-prompts/tactical-prompt.md) |
| [ai-commander-prompts/variants.md](ai-commander-prompts/variants.md) | How tool groups, fog, roster, scenario and message form change the prompt | **Current,** for the strategic prompt. The battle prompt is in [ai-commander-prompts/tactical-prompt.md](ai-commander-prompts/tactical-prompt.md) |
| [ai-commander-prompts/tactical-prompt.md](ai-commander-prompts/tactical-prompt.md) | The prompt of a commander in a tactical battle, section by section, with the port's builders and what differs | **Current** |
| [ai-commander-prompts/example-strategic-prompt.md](ai-commander-prompts/example-strategic-prompt.md) | One strategic consultation, from the exported data | **Current,** for the strategic prompt. The battle prompt is in [ai-commander-prompts/tactical-prompt.md](ai-commander-prompts/tactical-prompt.md) |
| [ai-commander-prompts/example-strategic-response.md](ai-commander-prompts/example-strategic-response.md) | One strategic reply, from the exported data | **Current,** for the strategic prompt. The battle prompt is in [ai-commander-prompts/tactical-prompt.md](ai-commander-prompts/tactical-prompt.md) |
| [licensing-and-data-v1.md](licensing-and-data-v1.md) | What the port takes, replaces and must credit, and the checks that enforce it | **Plan.** [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md) grows as dependencies are added. Its check is built (`AgentWars.Guardrails.Tests`) |
| [release-checklist.md](release-checklist.md) | The owner's steps to publish the repository and the preview, to update the release workflow's pinned actions, and to add signing later | **Current** |
| [known-test-failures.md](known-test-failures.md) | The tests that also fail on `main`, most of them only now and then under heavy load, with how each fails and when it was confirmed, so a full run does not blame a branch for them | **Current.** Kept by full test runs |
| [naming-conventions.md](naming-conventions.md) | How projects, files, namespaces and symbols are named in C#, the role suffixes, the frozen names, and the check that enforces them | **Current.** Enforced by `dotnet test AgentWars.Guardrails.Tests` |
| [terrain-pipeline.md](terrain-pipeline.md) | What the generated map packs hold, the resolutions, the regional packs, the rules for them, and how `GameMapLoader` reads them | **Current** |
| [region-vs-region.md](region-vs-region.md) | The 24 maps with their homes and costs, how a new match is set up (seed, seats, homes, doctrine, unit caps, opening units, birth origins and control) and when it ends | **Current.** Folds in the reference's game size and region summary documents |
| [agent-effectiveness.md](agent-effectiveness.md) | Counts of build-fix loops, runtime-error loops, audit-fix cycles and correction prompts per task, so later milestones have numbers to compare with | **Living record.** Started in G0.2 |
| [data/](data/) | The CSVs behind the README's time and token figures: per milestone, per model, per activity, and the category list. Made by `python -m tools.effort_stats` | **Generated.** Rerun the tool to refresh |
| [media/](media/) | The pictures of the README and the guide, and the charts. Made by `python -m tools.doc_shots` and `python -m tools.doc_charts` | **Generated.** [tools/doc_shots/README.md](../tools/doc_shots/README.md) lists the reference's pictures that are still missing |

---

## Which Side Wins a Disagreement

- **Rules and mechanics:** the C# engine in this repository is first authority, as `src/` is in the reference. The core passed its parity gate (G3) on December 19, 2026 ([parity-gate.md](parity-gate.md)). Until that date the reference engine at tag `v3.10.3` was first authority, and a document that disagreed with it was fixed. Now a document that disagrees with the C# engine is fixed.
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
| `ux-specification.md` | [ux-specification.md](ux-specification.md), with the screen inventory and the multiplayer surfaces | Done (G1), and kept current |
| `ux/` (33 element documents) | `ux/`, translated to Godot terms, each one just before its screen is built. 16 were written in G4.1, the replay panel's in G4.5, and 12 in G4.2 | G4, and G5 for the three tactical battle documents (written) |
| `ui-style-guide.md` | [ui-style-guide.md](ui-style-guide.md) | Done (G4.1) |
| `naming-conventions.md` and `naming-conventions-contract-v1.md` | [naming-conventions.md](naming-conventions.md), one C# naming contract, checked by `AgentWars.Guardrails.Tests` | Done (G2.2) |
| `terrain-pipeline.md` | [terrain-pipeline.md](terrain-pipeline.md), without the Electron parts | Done (G2.2) |
| `game-size-unit-caps.md`, `region-vs-region.md`, `region-summary-1.md` | [region-vs-region.md](region-vs-region.md), with the caps and the regional map facts folded in | Done (G3.1) |
| `ai-tools.md` | [ai-tools.md](ai-tools.md), with the battle tools | Done (G3.5, G3.7) |
| `hybrid-ai.md` | [hybrid-ai.md](hybrid-ai.md), with battles | Done (G3.5), with the talk round in G3.6 and battles in G3.7 |
| `ai-commander-prompts/` | [ai-commander-prompts/](ai-commander-prompts/README.md), the strategic documents first | Strategic part done (G3.5), the talk prompt (G3.6) and the tactical prompt (G3.7) |
| `commander-messages.md` | [commander-messages.md](commander-messages.md), restated for several human seats, with battle talk | Done (G3.6, G3.7) |
| `save-files.md`, `match-recording.md` | [save-files.md](save-files.md), with the recorder folded in, so there is no separate `match-recording.md` | Done (G3.8) |
| `match-statistics.md` | [match-statistics.md](match-statistics.md) | Done (G4.3) |
| `how-to-play.md` | [how-to-play.md](how-to-play.md), with hosting and joining, the dedicated host and recordings added | G8.3 |
| `releasing.md`, `release-notes/` | Same names | G8, starting with the preview (G8.4 and G8.5) |
| `match-video.md` | Only if the video tools move to this repository | When needed |
| `poc-analysis.md` (historical) | None. Read in the reference for context | Not ported |

When a document here replaces a reference link, update the links that point at the reference copy.

---

## How to Write `doc/` Changes

- Edit documents in place. Working specs, execution plans and debugging notes go in `.spec/`, with a `YYYY-MM-DD-` filename prefix.
- Take numbers, names and limits from the code, and name the symbol they come from. Name a C# symbol. A reference symbol stays only in a section that has not been checked against the engine yet.
- Keep plan identifiers from `.spec/` out of `doc/`. Phase and milestone names from the development plan (G0 to G9) are fine.
- Use one `#` title, nest headings in order without skipping a level, and break paragraphs where the topic changes.
- Match the voice, heading style and table layout of the document you are editing.
