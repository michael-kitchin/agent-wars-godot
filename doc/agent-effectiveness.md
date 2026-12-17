# Agent Effectiveness Record

This record holds the first set of numbers on how well coding agents do Godot .NET work in this repository. Every milestone counts the same way, so later ones can be compared with the numbers here. A rising count on core work is a warning to make the pieces smaller. The counts do not decide whether the port continues.

## What Is Counted

- **Build-fix loops:** failed builds or analyzer runs that needed a code change.
- **Runtime-error loops:** Godot runs, including load checks, whose output or exit code showed an error that needed a change. Deliberate failures are left out.
- **Audit-fix cycles:** review passes that led to a code change for that task.
- **Correction prompts:** messages from the user that corrected an agent's work on that task.

Name a task by what it builds. Where a count is missing, write `Not recorded` and do not estimate. If an audit-fix cycle spans tasks, count it for each task it changed.

## G0.2 Learning Project

| Task | Build-Fix Loops | Runtime-Error Loops | Audit-Fix Cycles | Correction Prompts | Hours (User) |
|---|---|---|---|---|---|
| Toolchain setup | 0 | 0 | 0 | 0 | |
| Project skeleton | 0 | 0 | 1 | 0 | |
| MCP servers | 0 | 0 | 0 | 0 | |
| Hex geometry | 1 | 0 | 2 | 0 | |
| Board and camera | 0 | 0 | 1 | 0 | |
| Selection and token | 0 | 0 | 1 | 0 | |
| Background survey | 0 | 0 | 2 | 0 | |
| Peer link | 0 | 0 | 1 | 0 | |
| Ready exchange | 0 | 1 | 2 | 1 | |
| Learning record | 0 | 0 | 0 | 0 | |

## G0.2 Hypothesis

The G0.2 milestone makes two claims. Neither has a verdict yet. The user fills in both verdicts, and the hours in the table above.

- **Predicting where a Godot concept lives:** by the end, you can predict whether a concept belongs in a scene or a script, a node or a resource, a signal or a direct call. To be filled in by the user.
- **Runtime-error loops per task fall between the first and last tasks:** the first client task, board and camera, had 0 runtime-error loops, and the last, ready exchange, had 1. It was a crash when a copy closed while its network task was still waiting, found in the final review.

## G2.1 Solution Skeleton and Host Loop

| Task | Build-Fix Loops | Runtime-Error Loops | Audit-Fix Cycles | Correction Prompts | Hours (User) |
|---|---|---|---|---|---|
| Solution and logger | 1 | 0 | 1 | 0 | |
| Godot shell | 0 | 0 | 0 | 0 | |
| Seats and stub game | 2 | 0 | 1 | 0 | |
| Views and commanders | 0 | 0 | 1 | 0 | |
| Protocol and in-process transport | 1 | 0 | 1 | 0 | |
| Host session | 3 | 0 | 2 | 0 | |
| Console runner | 0 | 0 | 1 | 0 | |
| Socket transport and two processes | 2 | 0 | 1 | 0 | |
| Documentation | 0 | 0 | 1 | 0 | |

## G2.2 Map Data, Shared Geometry and Guardrails

The agents that built this milestone did not record their build-fix and runtime-error loops.

| Task | Build-Fix Loops | Runtime-Error Loops | Audit-Fix Cycles | Correction Prompts | Hours (User) |
|---|---|---|---|---|---|
| Seat ceiling | Not recorded | Not recorded | 0 | 0 | |
| Map packs and checksums | Not recorded | Not recorded | 1 | 0 | |
| Data pipelines | Not recorded | Not recorded | 0 | 0 | |
| Hex cells and the golden check | Not recorded | Not recorded | 1 | 0 | |
| Distances across faces and map resolutions | Not recorded | Not recorded | 2 | 0 | |
| Terrain cover rules | Not recorded | Not recorded | 1 | 0 | |
| Map extent and Web Mercator | Not recorded | Not recorded | 1 | 0 | |
| Naming contract and check | Not recorded | Not recorded | 1 | 0 | |
| Godot, project reference and notices checks | Not recorded | Not recorded | 1 | 0 | |
| Pull request checks | Not recorded | Not recorded | 0 | 0 | |

## G2.3 Model Calls and Storage

The agents that built this milestone did not record their build-fix and runtime-error loops. The audit-fix cycles are from the first review of the whole milestone.

| Task | Build-Fix Loops | Runtime-Error Loops | Audit-Fix Cycles | Correction Prompts | Hours (User) |
|---|---|---|---|---|---|
| API keys, limits for each key and error text | Not recorded | Not recorded | 1 | Not recorded | |
| The chat transport | Not recorded | Not recorded | 1 | Not recorded | |
| The model list, capabilities and request choices | Not recorded | Not recorded | 0 | Not recorded | |
| The OpenRouter client | Not recorded | Not recorded | 1 | Not recorded | |
| The match file and its stored text | Not recorded | Not recorded | 1 | Not recorded | |
| Tables for the map, seats, units and economy | Not recorded | Not recorded | 1 | Not recorded | |
| Tables for orders, fog, hires and reports | Not recorded | Not recorded | 0 | Not recorded | |
| The background writer | Not recorded | Not recorded | 1 | Not recorded | |
| The host writes every match | Not recorded | Not recorded | 0 | Not recorded | |
| The map under load | Not recorded | Not recorded | 1 | Not recorded | |

## G3.1 Match State, Maps and Scenarios

| Task | Build-Fix Loops | Runtime-Error Loops | Audit-Fix Cycles | Correction Prompts | Hours (User) |
|---|---|---|---|---|---|
| Golden maps and starting positions | 0 | 0 | 0 | 0 | |
| Random number generator for each purpose and replay | 2 | 0 | 1 | 0 | |
| Unit types, unit IDs, side codes and nicknames | 0 | 0 | 2 | 0 | |
| Map catalog, manifests and pack reader | 0 | 0 | 1 | 0 | |
| Terrain, features and home regions | 1 | 0 | 1 | 0 | |
| Birth country and origin area of every cell | 1 | 0 | 1 | 0 | |
| Match state, seats and settings | 1 | 0 | 2 | 0 | |
| Opening units, birth origins and control | 4 | 0 | 1 | 0 | |
| Home loss, knockouts and win rules | 3 | 0 | 2 | 0 | |
| Turn lifecycle and all-human matches | 3 | 0 | 1 | 0 | |
| Remaining documents | 0 | 0 | 1 | 0 | |

## G2.4 Map Proof

Counts for the tasks that were built before the run was interrupted and resumed are not recorded, because the record of them did not survive it. The counts for the later tasks are from their own builds and Godot runs. The first review pass of the whole milestone changed the code of the tasks that show an audit-fix cycle, and the second changed the code of those that show two.

| Task | Build-Fix Loops | Runtime-Error Loops | Audit-Fix Cycles | Correction Prompts | Hours (User) |
|---|---|---|---|---|---|
| Windows export of the client | Not recorded | Not recorded | Not recorded | Not recorded | |
| Elevation tiles in the basemap pipeline | Not recorded | Not recorded | Not recorded | Not recorded | |
| Map projections and the display frame | Not recorded | Not recorded | 1 | Not recorded | |
| Elevation packs for the global map and Western Europe | Not recorded | Not recorded | Not recorded | Not recorded | |
| Reading the elevation packs | Not recorded | Not recorded | Not recorded | Not recorded | |
| The laid-out surface and its border distances | Not recorded | Not recorded | 1 | Not recorded | |
| Picking on the raised ground | Not recorded | Not recorded | 1 | Not recorded | |
| Raised terrain and the scrolling camera | Not recorded | Not recorded | 2 | Not recorded | |
| Territory, fog and selection | Not recorded | Not recorded | Not recorded | Not recorded | |
| Coins, trees and the route across 180 degrees | Not recorded | Not recorded | 1 | Not recorded | |
| A battle on the raised ground | 0 | 0 | 2 | 0 | |
| The test panel | 0 | 0 | 2 | 0 | |
| Frame time measurement and the exported map | 1 | 0 | 2 | 0 | |
| Documents of the map proof | Not recorded | Not recorded | Not recorded | Not recorded | |
| Border, color and projection changes after the first trial | 1 | 1 | 0 | 1 | |

## G3.2 Movement, Fog and Production

| Task | Build-Fix Loops | Runtime-Error Loops | Audit-Fix Cycles | Correction Prompts | Hours (User) |
|---|---|---|---|---|---|
| Movement, production and turn results exported from the reference | 0 | 0 | 0 | 0 | |
| Two recorded matches and the documents that required three | 0 | 0 | 0 | 0 | |
| Movement traits and sea access | 0 | 0 | 0 | 0 | |
| One-turn moves | 1 | 0 | 0 | 0 | |
| Routes | 2 | 0 | 0 | 0 | |
| Match state with orders, production and intel | 0 | 0 | 0 | 0 | |
| Fog for each seat | 3 | 0 | 0 | 0 | |
| Standing orders | 2 | 0 | 1 | 0 | |
| Build queues | 1 | 0 | 0 | 0 | |
| Control and production | 4 | 0 | 1 | 0 | |
| Mercenaries and knockouts | 3 | 0 | 0 | 0 | |
| A whole turn | 4 | 0 | 1 | 0 | |
| Seat edits and seat views | 4 | 0 | 0 | 0 | |
| The host plays the real match and the stub is deleted | 6 | 0 | 2 | 0 | |
| The console runner plays a real map | 0 | 0 | 0 | 0 | |
| Remaining documents | 0 | 0 | 0 | 0 | |

## G3.3 Combat and Air Power

| Task | Build-Fix Loops | Runtime-Error Loops | Audit-Fix Cycles | Correction Prompts | Hours (User) |
|---|---|---|---|---|---|
| Combat facts of the two recorded matches | 0 | 0 | 0 | 0 | |
| Exported combat turns, fire and weather | 0 | 0 | 0 | 0 | |
| Bonuses, the calendar, weather and majority areas | 2 | 0 | 0 | 0 | |
| Weather in moves and routes, tech in mercenary prices | 1 | 0 | 0 | 0 | |
| Rubble, damage and queue pruning | 1 | 0 | 0 | 0 | |
| Carriers and their effect on orders, pay and hires | 2 | 0 | 0 | 0 | |
| The order set and the check of fire, strikes and drops | 3 | 0 | 0 | 0 | |
| Ferry routes and whole order sets | 2 | 0 | 0 | 0 | |
| Automatic fire from standing orders | 2 | 0 | 0 | 0 | |
| Hit numbers, dice and fortification losses | 0 | 0 | 0 | 0 | |
| Missile launches and the replay of reference turns | 4 | 0 | 0 | 0 | |
| Air strikes with anti-air and counter-fire | 3 | 0 | 0 | 0 | |
| Air drops | 0 | 0 | 0 | 0 | |
| Ranged fire and return fire | 2 | 0 | 0 | 0 | |
| Head-on contact, moves and ferries | 3 | 0 | 0 | 0 | |
| Melee and sieges | 3 | 0 | 0 | 0 | |
| The whole turn | 3 | 0 | 0 | 0 | |
| Recorded turns compared whole | 2 | 0 | 0 | 0 | |
| Combat reports and views | 3 | 0 | 0 | 0 | |
| Order sets in the host and commanders | 3 | 0 | 0 | 0 | |
| Scripted seats fight | 1 | 0 | 0 | 0 | |
| Remaining documents | 0 | 0 | 0 | 0 | |

## G3.4 Sealift and Airlift

| Task | Build-Fix Loops | Runtime-Error Loops | Audit-Fix Cycles | Correction Prompts | Hours (User) |
|---|---|---|---|---|---|
| Boarding, slot edits, landings and Neutral transports exported from the reference | 0 | 0 | 0 | 0 | |
| Cargo slots and transport hexes | 1 | 0 | 1 | 0 | |
| The cargo slot edit in the core and the protocol | 1 | 0 | 1 | 0 | |
| Boarding orders: checked, merged and applied when the turn opens | 2 | 0 | 2 | 0 | |
| Going ashore by a move, with one rule for each kind of seat | 1 | 0 | 2 | 0 | |
| Neutral transports | 0 | 0 | 1 | 0 | |
| Exported turns compared whole, crowded turns with cargo, hosted matches | 3 | 0 | 0 | 0 | |

## G3.5 The Hybrid AI

| Task | Build-Fix Loops | Runtime-Error Loops | Audit-Fix Cycles | Correction Prompts | Hours (User) |
|---|---|---|---|---|---|
| Consultations exported from the reference, and the reader of their tables | 1 | 0 | 0 | 0 | |
| Operations of the recorded matches | 0 | 0 | 0 | 0 | |
| Exported tables as a match state, and the 50 exported turns replayed | 0 | 3 | 0 | 0 | |
| The commander's memory in the state, the file and the knockout | 0 | 3 | 0 | 0 | |
| Text rules of JavaScript, hex codes and the commander's view | 1 | 0 | 0 | 0 | |
| What a turn leaves behind for a commander: facts, loss notes and loss events | 1 | 0 | 0 | 0 | |
| The rules text, the heading helpers and the rules tool | 2 | 2 | 0 | 0 | |
| The rest of the system prompt and the opening and repair requests | 4 | 6 | 0 | 0 | |
| The JSON schema of the answer | 2 | 0 | 0 | 0 | |
| The commander workspace and the tools for memory, orders, production and mercenaries | 3 | 1 | 0 | 0 | |
| The operational map, and the map, route and distance tools | 3 | 3 | 0 | 0 | |
| Assessment and combat estimates | 1 | 1 | 0 | 0 | |
| The tool list and the tool runner | 0 | 0 | 0 | 0 | |
| Postures and campaigns by land | 2 | 0 | 2 | 0 | |
| Campaign lifts, operations and the tick after a turn | Not recorded | Not recorded | Not recorded | Not recorded | |
| The automatic orders of a model-led seat | Not recorded | Not recorded | Not recorded | Not recorded | |
| The sections of the briefing and the whole prompt | Not recorded | Not recorded | Not recorded | Not recorded | |
| Reading a reply, applying it and building its orders | Not recorded | Not recorded | Not recorded | Not recorded | |
| The decision to consult and the consultation loop | Not recorded | Not recorded | Not recorded | Not recorded | |
| Model-led seats in the host and the console options | Not recorded | Not recorded | Not recorded | Not recorded | |

## G3.6 Commander Messages and Agreements

| Task | Build-Fix Loops | Runtime-Error Loops | Audit-Fix Cycles | Correction Prompts | Hours (User) |
|---|---|---|---|---|---|
| Talks exported from the reference, and the shared reader of their tables | 1 | 0 | 0 | 0 | |
| Agreements of the recorded matches | 0 | 0 | 0 | 0 | |
| The tool runner's fault guard | 0 | 0 | 0 | 0 | |
| Match options, who may write to whom, and the caps on agreements | 1 | 0 | 0 | 0 | |
| Messages, drafts and stances in the state and the match file | 1 | 0 | 0 | 0 | |
| Agreements in the state and the match file | 1 | 0 | 0 | 0 | |
| Limits, and recording what a reply offers | 4 | 0 | 0 | 0 | |
| Knockouts and changed options | 3 | 0 | 0 | 0 | |
| Pact rules of campaigns, operations and postures, and the exported turns replayed | Not recorded | Not recorded | Not recorded | Not recorded | |
| The messages and agreements parts of the strategic prompt, and what an orders reply decides | Not recorded | Not recorded | Not recorded | Not recorded | |
| The talk prompt, the talk call, and the round of talks | Not recorded | Not recorded | Not recorded | Not recorded | |
| Messages between humans, and what each client receives | Not recorded | Not recorded | Not recorded | Not recorded | |
| Knocked-out players, the host seat's options and the console options | Not recorded | Not recorded | Not recorded | Not recorded | |

## G3.7 Tactical Battle Rules

| Task | Build-Fix Loops | Runtime-Error Loops | Audit-Fix Cycles | Correction Prompts | Hours (User) |
|---|---|---|---|---|---|
| Battles exported from the reference, and the shared reader of their files | 0 | 0 | 0 | 0 | |
| The battle area, its codes, the ranges and the cell terrain | 1 | 0 | 0 | 0 | |
| The battle options, and the battle in the state and match file | 0 | 0 | 0 | 0 | |
| Enter costs, budgets, and road and railway links of battle marches | 3 | 0 | 0 | 0 | |
| March planner, beat search, plan cache, and legal destinations of a battle | 2 | 0 | 0 | 0 | |
| Order checks of a battle beat: march outcomes, strikes, embarks, ferries | 3 | 0 | 0 | 0 | |
| Marches of a battle beat carried out: stops, projections, cargo sync and head-on contact | 3 | 0 | 0 | 0 | |
| Parties, previous hexes and the placement of a battle | 3 | 0 | 0 | 0 | |
| Starting a battle: the session start, the cargo baseline, the callback stash and the restore checks | 3 | 0 | 0 | 0 | |
| Ranged targets, line of sight, cover and the sweep of a battle | Not recorded | Not recorded | Not recorded | Not recorded | |
| Air strikes, drops, rubble and fortification soak of a battle, and the strikeable infrastructure test | 3 | 0 | 0 | 0 | |
| Air and ranged phase, boarding, slot edits, ferries and composite orders of a battle | Not recorded | Not recorded | Not recorded | Not recorded | |
| Melee, quiet beats and the phase order of a beat, and the origin of a sub-unit | Not recorded | Not recorded | Not recorded | Not recorded | |
| The commander's view of a battle and the battle tools | 4 | 0 | 0 | 0 | |
| The battle briefing: assessments, Best Options, Recent Beat Notes and Active Callbacks | 6 | 0 | 0 | 0 | |
| The battle system prompt and answer format | 5 | 0 | 0 | 0 | |

## G4.1 Playable Map

| Task | Build-Fix Loops | Runtime-Error Loops | Audit-Fix Cycles | Correction Prompts | Hours (User) |
|---|---|---|---|---|---|
| Style guide, shared UX documents and element documents | 0 | 0 | 0 | 0 | |
| Flag pictures | 3 | 2 | 0 | 0 | |
| Birth hexes and flag codes in seat views | 1 | 0 | 0 | 0 | |
| What a seat may watch of a turn, and the playback message | 3 | 0 | 0 | 0 | |
| The observer role | 3 | 0 | 0 | 0 | |
| Starting and talking to a local match | 1 | 0 | 0 | 0 | |
| Hex codes and the seat and interface colors | 2 | 0 | 0 | 0 | |
| Side names, unit piles, marks, last-seen markers and camera framing | 2 | 0 | 0 | 0 | |
| Faster terrain build, measured | 3 | 0 | 0 | 0 | |
| Order checks and drafts in the client | 3 | 0 | 0 | 0 | |
| Panel, console, top bar and new-game models | 2 | 0 | 0 | 0 | |
| The playback timeline | 3 | 1 | 0 | 0 | |
| Cargo, landings and Neutral transports in playback | 0 | 0 | 0 | 0 | |
| Order lines, reach outlines and drafts on the map | Not recorded | Not recorded | Not recorded | Not recorded | |
| Play back each resolved turn on the map | 3 | 0 | 0 | 0 | |
| The minimap and the relief setting | 3 | 0 | 0 | 0 | |
| Airport, seaport and city marks as the reference draws them | 4 | 0 | 0 | 0 | |
| Observe, knocked out and the end of a match | 4 | 0 | 0 | 0 | |
| Removing the map proof's test panel and measuring a real match | 4 | 0 | 0 | 0 | |
| The playable client in the documents | 0 | 0 | 0 | 0 | |

## G4.5 Electron Match Replay

| Task | Build-Fix Loops | Runtime-Error Loops | Audit-Fix Cycles | Correction Prompts | Hours (User) |
|---|---|---|---|---|---|
| Reading a recording as views, playback and sight lines | Not recorded | Not recorded | Not recorded | Not recorded | |
| Missiles with the air strikes, and the ranged stages as the reference plays them | Not recorded | Not recorded | Not recorded | Not recorded | |
| Playing a recording turn by turn, with its panel | Not recorded | Not recorded | Not recorded | Not recorded | |
| The slider, the turn field and the keys | Not recorded | Not recorded | Not recorded | Not recorded | |
| Sight lines on the map | 1 | 0 | Not recorded | 0 | |
| The result of a finished recording | 1 | 0 | 0 | 0 | |
| Measuring a playing recording, and the documents | 0 | 0 | 2 | 0 | |

## G4.2 Console, Panels and Dialogs

| Task | Build-Fix Loops | Runtime-Error Loops | Audit-Fix Cycles | Correction Prompts | Hours (User) |
|---|---|---|---|---|---|
| Hex tooltips and the stack callout's Transport tab | Not recorded | Not recorded | Not recorded | Not recorded | |
| Build popups, mercenaries and several build queues | Not recorded | Not recorded | Not recorded | Not recorded | |
| The console's Reports tab, with its Players, Forces and Build tabs left disabled | Not recorded | Not recorded | Not recorded | Not recorded | |
| Settings, the game menu and the title screen | Not recorded | Not recorded | Not recorded | Not recorded | |
| The new-game screen, commander models and keys, and the map preview | Not recorded | Not recorded | Not recorded | Not recorded | |
| Commander state, cost, tool groups and the activity log | Not recorded | Not recorded | Not recorded | Not recorded | |
| The commanders' words, agreements, stances and postures for every human | Not recorded | Not recorded | Not recorded | Not recorded | |
| The minimap's tabs, the legend, and weather, tech and production on the map | Not recorded | Not recorded | Not recorded | Not recorded | |
| Frame times, documents and the record | Not recorded | Not recorded | Not recorded | Not recorded | |

The agent runs that built this milestone did not keep the counts, so none is estimated here.
