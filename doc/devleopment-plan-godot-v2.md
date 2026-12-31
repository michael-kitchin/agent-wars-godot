# Strategic Development Plan: Agent Wars Godot Port

*Version 2.2, December 13, 2026. Puts a playable preview, shown in a video and released with the source, ahead of the full release. Version 2.1 (December 12, 2026) reorganized the remaining work of version 2.0 (December 10, 2026) into three steps. Version 2.0 superseded the Godot port plan v1.1 (September 2026). The filename keeps the project's historical spelling.*

---

## Status and Context

The Electron build is at **3.10.3** and is feature complete for what it set out to do, with one exception: it has no multiplayer. Since the v1.1 plan was written at milestone 2.4, that build has added regional maps, two to four sides with one commander each, save and load, missiles, fortifications, credits and mercenaries, weather, origin and tech bonuses, commander messages, agreements and propaganda, engine-run operations and postures, match recording, replay, charts, a self-hosted hillshade basemap, and a docked-console UI.

Two decisions were made on December 10, 2026:

1. **Port to Godot with C#.** Not TypeScript through a community binding, and not GDScript.
2. **Design multiplayer in from the ground level.** Every seat, human or AI, is a peer of one authoritative host from the first line of C#. The Electron build gets no multiplayer work.

A match may have any mix of human and AI seats, from two up to the map's maximum (six on the global map, three to six on a regional map), **including no AI seat at all** (made explicit on December 12, 2026).

This plan replaces v1.1 because the reference game is roughly three times the size v1.1 planned for, and because multiplayer changes who owns the game state.

### What Changed in Version 2.2

The user wants to film the port beside the Electron build for YouTube and other platforms, and to publish the source and a playable build with the video or shortly after it. Apart from that replay, the finished game has the same scope. What changed is mostly the order:

- **A preview release comes first,** with its own section, The Preview Release. It is playable but not polished.
- **The client starts now.** G4.1 runs beside the rest of the core, and no longer waits for the core parity gate.
- **The video compares the same match in both games.** The port gains a replay of Electron recordings (G4.5), which is new work.
- **Battles, saves, charts, networking and most of the polish come after the preview.** The replay of the port's own matches is built too, and so is the replay of a battle's beats.
- **Builds are signed,** for the port and for the Electron build (the preview excepted, decided December 15, 2026). Earlier versions of this plan shipped them unsigned.

In the documents of this repository, "the first release" still means the full release (G8.3). The earlier build is always called the preview.

### What Changed in Version 2.1

Version 2.0 treated the port as a series of experiments, with an hour cap and a decision to stop or go on after each one. The groundwork is now built, the reference has working code and tests for most of what is left, and the owner has decided to go ahead with the port. So the remaining work is now three steps:

1. **Port the core:** the rules, the AI and the host's storage, in one continuous run.
2. **Prove the map:** alongside step 1, because it does not depend on the rules.
3. **Build the client and release it:** once the first two are done.

The finished game has the same scope. What changed:

- **The foundation spike and its gate are gone.** G2.2 is now the first slice of the core port, G2.3 joins the AI slices, and G2.4 is step 2. The spike's technical criteria moved to the checks that end steps 1 and 2. Its hour cap and its audit-cycle trend are dropped.
- **Hour budgets no longer decide scope.** The old estimates stay only as a guide to relative size.
- **The user reviews larger pieces, less often,** at the points listed in The Three Steps. Agents do not wait for a review before they continue.
- **The map data and the Python pipelines move into this repository** at the start of step 1.

Milestone names stay the same, because other documents refer to them.

### What Changed Since v1.1

| Topic | v1.1 (September 2026) | v2.x (this plan) |
|---|---|---|
| Reference build | Milestone 2.4, about one global scenario | 3.10.3 at tag `v3.10.3`, global plus 23 regional maps, two to four sides |
| Reference size | Not measured | About 138k lines in `src/main`, 59k in `src/renderer`, 57k in `src/shared` (TypeScript, tests excluded), plus about 730 test files |
| Specs | Game vision v2, combat rules v3, MCP tools spec v6 | The maintained `doc/` suite of the reference repository, which is current with the code |
| Multiplayer | Out of scope | Designed in from G2; LAN or direct-connect play in G6 |
| Save and load | New work in the port | Exists in Electron; the port redesigns it for a host with many seats |
| Replay and recording | Basic turn replay was new work | Recorder, replay and charts exist in Electron; the port reaches parity |
| UI design | Done inside the presentation milestones | Its own phase (G1), before the client, on paper |
| pocketken.H3 | Believed unmaintained since about 2022 | Version 4.5.0.1 (July 2026), ports H3 C 4.5.0, Apache-2.0 |

### What Carries Forward

- **The rules, the AI design and the prompts.** The port reproduces the reference game's behavior. Rule changes waited until the core passed its parity gate on December 19, 2026, and are allowed now, each in its own change with its tests.
- **The documentation suite.** The reference `doc/` folder is the primary input, and this repository grows its own copy of it ([README.md](README.md)).
- **The generated data.** Terrain, region, weather, naming and basemap packs are reused as data. The packs and the Python pipelines that build them are copied into this repository, not rewritten (G2.2). The basemap pipeline gains one step, which writes elevation tiles for the 3D relief (G2.4).
- **The process.** Coding agents, the cycle of plan, audit, implement and audit, the coding rules, and `.spec` execution plans.

### What Does Not Carry Forward

- **Code.** No TypeScript is run or embedded by the Godot build. The reference code is read to settle ambiguity and is the authority when a document disagrees with it, until the port passes parity (see [README.md](README.md), Which Side Wins a Disagreement).
- **Electron, Leaflet, uPlot, better-sqlite3 and the npm-based guardrails.** Each gets a C# or Godot replacement ([licensing-and-data-v1.md](licensing-and-data-v1.md)).
- **The one-human assumption.** In the reference code, `HUMAN_SEAT_ID` is used in 103 source files. The port has no equivalent constant ([multiplayer-v1.md](multiplayer-v1.md)).

---

## Planning Assumptions

**Agents write the code.** No hand-authored production code. The user's time goes to playtesting, answering questions and reviewing pull requests. Judging the map is done, and two matches that were already recorded stand in for new ones.

**The reference decides what is correct.** Agents can compare rules, briefings and geometry with the reference without the user. The look of the map and the feel of the client cannot be checked that way, so the user judges those.

**Work is split into slices.** The reference is about 254,000 lines of TypeScript without its tests, far more than one agent can hold at once. A difference in rounding or iteration order compiles, looks right, and spreads into everything built on it. Each slice is therefore compared with the reference before the next one builds on it.

**No date or total is promised.** Version 2.0 estimated 515 to 920 hours for someone steering agents through small milestones. That figure does not describe this way of working, and no measured replacement exists yet. Forecast the rest after the first core review point (see Relative Size).

**Every review point is a safe place to pause.** It leaves something that builds, passes its tests and can be run.

**Prompts are frozen during the core port.** The core port is done: the core parity gate passed on December 19, 2026. Until then the briefing format, system prompts and response contract did not change, so AI behavior stayed comparable across builds. A change is allowed now, on purpose, in its own change with the tests that compare the prompts.

**The Electron build stays live.** It remains the build for YouTube matches and talks until the port beats it. It takes fixes only, so it stops being a moving target.

**No commercial release.** The endpoint is a packaged, distributable, free build on GitHub. A free Steam build follows it. The EarthEnv non-commercial term still applies to the terrain data ([licensing-and-data-v1.md](licensing-and-data-v1.md)).

---

## The Three Steps

| Step | Milestones | Starts when | Ends when |
|---|---|---|---|
| Groundwork | G0, G1 and G2.1 | Built | Two recorded matches stand in for the three finished reference matches, and the mockups are playtested, or the user skips that test. Neither holds up later work |
| 1. Port the core | G2.2, G2.3 and G3 | Built | The core parity gate passes. It passed on December 19, 2026 ([evidence](parity-gate.md)) |
| 2. Prove the map | G2.4 | G2.2 is done, then alongside the rest of step 1 | The map check passes, including the user's acceptance. It passed on December 12, 2026 |
| 3. Build the client and release it | G4 to G8 | Step 2 has ended and the check that joins the map with the host has passed, both on December 12, 2026. G4.1, G4.5, G4.2, G7.4 and G4.6 are built, and the rest goes on beside step 1 | The preview is out first, then the first release, which has passed its playtest (G8) |

The Preview Release, below, gives the order of work across steps 1 and 3.

### How a Step Runs

- **One execution plan per step,** in `.spec`, divided into slices. It stays open until the step's last pull request. Detail the next few slices closely and the later ones lightly, then fill those in as the earlier ones land.
- **One slice at a time within a step.** Port the reference's tests with the code they cover, make them pass, compare with the reference, have a fresh agent audit the result, and fix what it finds. Update the documents it changes, and write the port's copy of a reference document when [README.md](README.md) says its milestone needs one. A slice with an unexplained mismatch is not done.
- **Two branches at a time.** One works on the core and the other on the client. They meet in the seat views, the host protocol and the documents. The core's branch owns changes to the first two. Whichever branch merges second takes the new `main`, and every test runs again on the combined code.
- **No pause between slices or at core review points.** At each core review point, agents open a pull request and continue on a branch built on top of it. Fixes the user asks for go into the branch under review and are then carried into the later ones.
- **Stop only when needed:** for a question only the user can answer, a mismatch the agents cannot explain, or work that depends on a check that has not passed. The full release waited for the core parity gate, which passed on December 19, 2026. The preview waits only for the checks in its own section.
- **Real model calls need the user's go-ahead.** Develop and test with scripted commanders and recorded replies, which cost nothing. Before the first real call, the user creates a separate OpenRouter key with a spending limit. Agents read it from the environment and never log or commit it.
- **Every pull request is checked automatically** on Windows and Linux, from the first slice of G2.2. A slice with a failing check is not done. The checks need no model key, no Godot window and no elevation sources.
- **Commits and pull requests still need the user's permission,** given for the run. Agents never merge, so a stack of open pull requests waits for the user, who merges them in order.

### Where the User Reviews

| Review point | What there is to look at |
|---|---|
| Core 1, after G2.2 and G3.1 | The copied map data and pipelines, ported geometry, maps, scenarios and the turn lifecycle, and the first measured porting rate |
| Core 2, after G3.2 to G3.4 | Strategic rules, with headless turns compared with the reference |
| Core 3, after G2.3 and G3.5 | Model calls and the AI commanders, with the briefing sections built so far compared with the reference. This is the largest review: the AI is about 65,000 of the engine's 140,000 lines |
| Video, after G4.5 | Both recorded matches replayed on the port's map, beside the Electron build |
| Preview, before it is published | A playable match against commanders that talk and make agreements (G3.6), the public repository's contents, and the download |
| Core 4, after G3.7 and G3.8 | Battles and saves, AI-only matches from the console, and the core parity gate |
| Map, after G2.4 | A running map to pan, zoom, turn and click. Reviewed and accepted on December 12, 2026 |
| Client, after each of G4 to G8 | A build to play. The preview review covers the parts of G4, G7 and G8 that come early |

### What Only the User Can Do

| Task | Needed by |
|---|---|
| Create an OpenRouter key with a spending limit, choose an inexpensive model, and approve the real matches | The preview's rehearsal matches |
| Open the signing accounts, which check the owner's identity: Azure Artifact Signing for Windows, and the Apple Developer Program for macOS | When signing is added, not for the preview, which ships unsigned. A check can take days, so start early. Azure's free and trial subscriptions do not work for signing |
| Decide how the repository goes public: with its history as it is, with the history rewritten, or as a new repository | Decided December 15, 2026: with its history as it is |
| Choose the match to film. The two recorded matches have four AI sides on the global map and stop after 14 and 13 turns, with no winner. To show an ending, play or finish one in the Electron build | Before filming |
| Film the video | Any time after G4.5 |
| Publish the video | With the preview, or shortly before it |
| Judge the map's look, exaggeration and projection (G2.4) | The end of step 2. Done on December 12, 2026 |
| Run the mockup playtest (G1.2), or decide to skip it | Useful before G4.2. Nothing waits for it |
| Arrange the playtests and the people for them. Two or three have agreed to a networked match (confirmed December 12, 2026) | The end of each phase from G4 |
| Find a clean Windows machine, and a person who has not built the project, for the preview's test | The preview |
| Find a Linux and a macOS machine to test builds on | The preview, for each of the two that it includes. Otherwise the start of G8 |
| Make the repository public | The preview (G8.5) |

These are optional, and nothing waits for them: the check of the MCP servers from inside Cursor (G0.2), and the hours and hypothesis verdicts in [agent-effectiveness.md](agent-effectiveness.md).

---

## The Preview Release

**Goal:** Film the same recorded match in the port and in the Electron build, side by side, and publish the source and a playable build with the video or shortly after it.

**The preview is** one human against AI commanders, or AI commanders only, on any map. It has strategic play from start to finish, commanders that talk and make agreements, and enough interface to set up, play and finish a match. Viewers should be able to see that it is the same game.

**The preview was planned as an unfinished build,** with tactical battles, saving and loading, the Build and Forces tabs, network play and the reference bug fixes left for later. All of them were built before it was published, so the preview has the scope of the first release (December 28, 2026):

- Tactical battles, for a player and between AI sides that an observer watches.
- Saving, loading and the replay of the port's own matches, battles included ([ux/save-and-load.md](ux/save-and-load.md), [ux/replay-panel.md](ux/replay-panel.md)).
- The Build and Forces tabs.
- Network play for two to six sides, with a dedicated host.
- The fixes to the 16 bugs copied from the reference (G8.2).

It is still called the preview, version `0.1.0-preview.1`, because it ships unsigned, for Windows first, and has not had the playtest of the first release. What still separates it from the first release (G8.3) is in the README's Known Limits and in What Only the User Can Do.

### Order of Work

Each column runs from top to bottom, and the two run at the same time. A milestone starts when the one above it in its column is merged.

| Core | Client and release |
|---|---|
| G3.4 Sealift and airlift. Done | G4.1 Map, units, orders and turn flow. Done |
| G3.5 The hybrid AI. Done | G4.5 Electron match replay. Done, so the side-by-side video can be filmed |
| | G4.2 Console, panels and dialogs. Done. Then G8.4 Signed builds |
| G3.6 Commander messages and agreements. Done | G7.4 Short visual pass. Done |
| Review of the combined build | G4.6 Chat panel and simple results. Done. Then G8.5 Public source and preview |

The new-game screen of G4.1 used scripted commanders, and only the console could name the models and key of the real ones that came with G3.5. G4.2 added the commander settings and keys that join them to this screen, and the stack callout's Transport tab, whose rules came with G3.4.

Both columns are done, and so is everything that the plan had put after the preview. G8.5 waits only for the owner's steps in [release-checklist.md](release-checklist.md), and for the owner's approval to publish the draft that [releasing.md](releasing.md) makes. Signing the Electron build needs nothing from the port, so it can start as soon as the Windows account is open.

**After the preview, as planned:** G3.7 and G3.8, the core parity gate, the rest of G4, G5, G6, the rest of G7, and G8.1 to G8.3. All of them were built before the preview was published (December 28, 2026).

### The Video

Both games replay the same Electron recording, so the matches are identical and no model is called. It can be filmed as soon as G4.5 is merged, long before the preview is published, and filmed again at no cost after the short visual pass (G7.4).

The video says that the match was played in the Electron build and is replayed in both. It shows the port's map, and not its AI. G3.6 is merged, so a short clip of the port's own commanders can be added.

The Electron replay also opens a turn report and the commanders' messages on each turn, and the port's replay does not have them. Close them or leave them out of the picture, so that the two maps can be compared.

### Before It Is Published

1. Every automated check passes on the combined code, and the AI's briefings match the reference's as G3.5 requires.
2. The user has reviewed the build. Matches on the global map and on two regional maps finish in the client with a real model, after the user's go-ahead and on the limited key. At least one has several AI commanders.
3. A person who has not built the project downloads the Windows build, types a key and finishes a match.
4. The release workflow and checks in G8.4 and G8.5 are done.

**What starting the client early costs.** Views and orders still change as the core grows, so some client code will be changed twice. The plan was also to publish the preview before the core parity gate. The gate passed first, on December 19, 2026, so a preview built after it has the checked rules. The README says that this is a preview.

---

## Target Architecture Summary

The full design is in [architecture-v1.md](architecture-v1.md), and the multiplayer model is in [multiplayer-v1.md](multiplayer-v1.md). The short version:

- **`AgentWars.Core`** is a C# class library with no Godot reference. It holds the rules, the turn lifecycle, pre-computation, the briefing generator, the AI tool services, the OpenRouter client and persistence.
- **One host owns the game.** The host holds the only authoritative state, runs resolution and every AI consultation, and sends each seat only its own view.
- **Every seat is a peer.** A seat is human or AI. A single-player game is a host with one human seat, running in the same process as its client. A match with only human seats needs no key and calls no model, unless the host sets up the optional stand-in commander.
- **Clients talk to the host through one protocol.** In-process calls for single-player, a socket for networked play. The Godot client never reads the database or the authoritative state.
- **The Godot project is presentation and input only.**

---

## Groundwork: Close-Out and Learning (G0)

**Goal:** Freeze the reference, harvest the data only it can produce, and learn the Godot .NET toolchain on a throwaway project.

**What you'll have at the end of G0:** A frozen, tagged reference build with two recorded matches and golden data; a working Godot 4.7 .NET toolchain with Cursor rules and MCP servers; and a first set of agent-effectiveness numbers.

### Milestone G0.1: Reference Freeze and Golden Data

**Build:**

1. **Pin the reference.** The reference is tag `v3.10.3`, which has the same rules and prompts as 3.10.2 and adds full-detail recording. The leftover 3.10.2 execution plan has already been moved out of `.spec/`. From here on, fix Electron bugs only when they would corrupt reference data or embarrass a public match.
2. **Extend the match recorder where parity needs it.** The recorder already writes frames per strategic turn and tactical beat, the committed orders of every owner, consultation summaries, and combat dice for playback (reference `doc/match-recording.md`). Add what the port's verification needs and the recorder lacks: every random draw in order (not only combat dice), each seat's view at the turn start, and every consultation's full briefing text and reply.
3. **Export golden data.** From h3-js: `latLngToCell` for a few hundred sample points, and boundaries, children, rings, local IJ and grid paths for the cells of the global map and two regional maps. The reference's production code imports 18 h3-js functions, including three directed-edge functions used for range perimeters; cover each one.
4. **Use two recorded matches.** On December 12, 2026 the user chose to use matches that don't have an end instead of recording three finished ones. There are two full-detail recordings of global matches with four AI sides: one with fog off and 14 resolved turns, and one with fog on and 13. `reference/recordings/` holds small extracts of both, with no prompt, reply or message. `recording:coverage` rejects a match without an end, so that check is no longer required.

   What the recordings don't cover is checked by other means:

   - **A regional map, a human seat, pursuit, desertion, rehire and dismissal:** matches and passes exported from the running reference (`reference/strategic-rules/`), and ported tests.
   - **A human battle, air strikes on airports and seaports, and an air drop under fog:** ported tests and exported results, when those rules are ported.
   - **Several human seats:** the port's own tests.
   - **The end of a match:** the tests of the win rules, because neither recording is finished.

   A difference that nobody can explain is a bug. One that is explained and harmless may be written down and kept, because the user doesn't need the port to repeat every calculation of the Electron version. This never allows an expected value to be changed, or a comparison loosened, to hide a difference that isn't explained.

**Hypothesis:** Each recorded turn holds everything the documents say a turn's outcome depends on. Check it against the reference combat rules and AI documents input by input before freezing.

**Learning focus:** What counts as observable behavior. The recording format is the contract the port must meet.

**Outcome so far (December 11, 2026):** Not complete.

- **Reference build.** 3.10.3 adds the opt-in full-detail recording (`AGENT_WARS_RECORD_FULL_DETAIL`), the `recording:coverage` check and the `golden:h3` export, and the reference is pinned to it.
- **Golden data.** The h3-js golden files are in `reference/h3/`, described in [reference/README.md](../reference/README.md).
- **Input audit.** It is the section What a Turn's Outcome Depends On in the reference's `doc/match-recording.md`. It found no unrecorded input that changes a result.
- **Matches.** The user chose two recorded matches that have no end in place of three finished ones (December 12, 2026). Extracts of both are in `reference/recordings/`, and what they don't cover is listed under the fourth build item above.

### Milestone G0.2: Godot .NET Learning Project

**Build:** A throwaway toy, not the real port. A flat plane with a few dozen hand-made hexes, a camera with pan and zoom, click selection, one unit token that moves hex to hex, and a side panel showing the selection. Add one background task that reports back through `CallDeferred` while the UI stays responsive. Then run two copies of the toy and pass a "ready" message between them over a socket.

**Set up the toolchain:**

- **Godot 4.7.2 .NET** (the project stayed on 4.7.2 until it moved to 4.8 on December 31, 2026) and the .NET SDK it requires. Verify the SDK version at setup.
- **A Cursor rules file for Godot C#.** `partial` classes deriving from Godot types, `[Export]` and `[Signal]`, 4.x node and method names, and a list of Godot 3 and GDScript idioms to reject. Grow it every time an agent makes a version mistake.
- **Godot MCP servers.** One that runs the project and returns its output and errors, and one that reads and edits scenes. Confirm both work from Cursor.

**Outcome so far (December 11, 2026):** The toolchain and the toy are built.

- **Toolchain.** Godot 4.7.2 .NET is installed outside the repository and found through `GODOT_PATH`. Two pinned MCP servers are configured for Cursor and Claude Code. Setup steps and commands are in [AGENTS.md](../AGENTS.md).
- **Toy.** `learning/HexToy/` has a 37-hex board under a pan and zoom camera, selection with one token, a cancellable background survey beside a frame readout, and a loopback ready exchange between two copies. The engine-free logic and its tests are separate from the Godot project.

Godot 4.8 came out on December 10, 2026, and the project stayed on 4.7.2 at first. The toy targeted `net8.0` and built with SDK 10.0.102, and the engine ran it on .NET 10.0.2. On December 31, 2026 the project moved to Godot 4.8, and the toy to `net10.0`. A headless load check reads Godot's output, because Godot exits with code 0 even when a script fails.

The first numbers are in [agent-effectiveness.md](agent-effectiveness.md). The windowed run and the two-copy run both passed on December 11, 2026. In the windowed run, the longest frame during a survey was about 25 ms. The two-copy run first exposed a crash on exit, when a worker thread called `CallDeferred` while Godot was shutting down. The toy is fixed, and the trap is in the Godot rules file.

The check from inside Cursor, the hours and the hypothesis verdicts are optional and wait for the user.

**Hypothesis:** By the end you can predict where a Godot concept lives: scene or script, node or resource, signal or direct call. Runtime-error loops per task fall between the first and last tasks.

**Anti-pattern warning:** This project is disposable. Do not extract "reusable" pieces from it. Its value is the rules file, the MCP setup, and what you learned about how agents fail in Godot.

---

## Groundwork: UI Design (G1)

**Goal:** Decide what the Godot client shows and how it behaves, on paper, before any client code exists. Dense data UI is Godot's weakest area and the reference's 59k-line renderer is the largest single port risk, so design it while it is still cheap to change.

**What you'll have at the end of G1:** A UX specification for the Godot client ([ux-specification.md](ux-specification.md)), low-fidelity mockups of the main screens, and a decision on the map's presentation (2D or tilted 3D). The element documents in `doc/ux/` come later, with the screens they describe.

**Why on paper first:** Everything here can be thrown away for the cost of the hours spent. It also tells the map work (G2.4) which risks to test.

### Milestone G1.1: Screen Inventory and Interaction Model

**Build:**

- **Inventory the reference UX suite.** The reference `doc/ux/` holds 33 element documents (4,232 lines) with a fixed heading set. They describe behavior mixed with DOM details: Leaflet panes, CSS, z-indexes and file paths. For each document, record in one inventory row what changes in Godot terms and for several humans. The full translations are written in G4 and G5. Start this repository's `doc/ux-specification.md` routing table from the same element list.
- **Add the multiplayer surfaces.** Host or join, seat assignment, waiting on other players, a player dropping and rejoining, human-to-human messages, and what each seat sees in charts and replay ([multiplayer-v1.md](multiplayer-v1.md)).
- **Define the interaction model.** One explicit interaction mode at a time, no stacked modals, and Escape always returns to the base map mode (the 2.45 lesson). List every mode and every transition.

**Outcome so far (December 11, 2026):** [ux-specification.md](ux-specification.md) has an inventory row or a named place for all 33 reference documents, the interaction modes, Escape's order, and the surfaces for several humans. It has no open questions.

**Moved on December 11, 2026:** translating the 33 element documents and writing `ui-style-guide.md` moved from here to G4 and G5. Nothing before the client needs them, the reference documents apply until they are replaced, and the map work (G2.4) could still change what they say. The old estimates for G4 and G5 do not count this work.

**Hypothesis:** Every function a player uses in the reference build has a place in the inventory, and every new multiplayer surface has a screen.

### Milestone G1.2: Mockups and Map Presentation Decision

**Build:** Low-fidelity mockups of the main screen, the new-game and lobby flow, the console tabs, the chat panel, the charts dialog, replay, a tactical battle, and the end-of-match screen. Decide the map presentation: a flat 2D map like the reference, or the tilted, relief-shaded 3D map in the spirit of a Total War campaign map that v1.1 proposed. Record the choice and why. G2.4 then tests that choice.

**Outcome so far (December 11, 2026):** Thirteen boards are drawn, on the [design canvas](https://claude.ai/artifact/UoLC2EPnS21bir6iv816DB) with PNG copies in [.spec/mockups](../.spec/mockups/), and the presentation is decided: a tilted 3D map with exaggerated relief, terrain hints and hovering coin tokens ([ux-specification.md](ux-specification.md)). The hypothesis below hasn't been tested with a playtester yet. That test is the last work in G1. It's most useful before G4.2, and since December 13, 2026 nothing waits for it. Its script is in [.spec](../.spec/2026-12-11-mockup-playtest-script.md).

**Hypothesis:** A playtester shown the mockups can say how they would do a full turn without explanation.

**Anti-pattern warning:** Mockups, not a design system. Color, type, layout and chrome come from the reference, through [ui-style-guide.md](ui-style-guide.md). The boards decide only what the reference does not have ([ux-specification.md](ux-specification.md), The Interface Matches the Reference).

---

## Groundwork: The Host Loop (G2.1)

**Goal:** Put the host and seat model in place before any rules, because everything else is built on it.

### Milestone G2.1: Solution Skeleton, Seats and the Host Loop

**Build:** The solution layout from [architecture-v1.md](architecture-v1.md). In `AgentWars.Core`, the seat list, a stub game state, turn resolution, per-seat view projection, the order envelope and the commanders. In `AgentWars.Host`, the host session, the protocol and both transports: in-process, then a socket between two processes on one machine. A console runner, which is `AgentWars.Host` itself, that plays two to four stub seats through ten turns of ready, commit and resolve.

**Hypothesis:** Adding a third seat, human or AI, needs no change outside the seat list. A client never receives state its seat may not see.

**Anti-pattern warning:** No actor framework, message bus or dependency-injection container. A host class, a seat list, a transport interface with two implementations, and plain records.

**Outcome so far (December 11, 2026):** The skeleton is built, and every automated test passes, including the two-process tests. The hours and the verdicts on the two claims are optional and wait for the user.

- **Solution.** `AgentWars.slnx` has `AgentWars.Core`, `AgentWars.Host`, `AgentWars.Presentation`, their two test projects and `AgentWars.Godot`, all on `net10.0`, with analyzers and warnings as errors. `AgentWars.Presentation` and `AgentWars.Godot` are shells. `tools/check_scene.py` loads the client headless and fails on a thrown script, which was checked once on purpose. It passed again in the final review, and so did HexToy's own build, tests and load check, so the port's root files do not affect the toy.
- **Seats and the stub game.** The stub game ports no reference rules. Core tests cover seat counts, the generator against values from the reference's algorithm in Node, order checks, turn resolution, views and the commander deadline.
- **First claim.** One host loop plays every seat list in the host tests: human with AI, AI with AI, three humans, human with two AIs, and two humans with two AIs. Only the seat list differs. Three humans and two humans with two AIs also play over sockets.
- **Second claim.** A hidden-state test encodes every message that three clients receive and finds no other seat's unit IDs, over both transports.
- **Waiting rules.** The first turn waits until every human seat has been claimed once. A dropped client's seat goes vacant and can be reclaimed, and orders it had committed still count. Ready can be taken back. A commander that never finishes or gives illegal orders, a client that stops reading, a connection that fails and a client that sends a bad line each fail alone. A flood of requests from one client does not cut off another that reads slowly.
- **Console program.** `AgentWars.Host` has local, host and join modes. All three are tested through `MatchRunner`, with host and join playing one match over a socket in one process. Another test starts the host and its joiners as separate processes and passes for two humans, two humans with an AI, and three humans. The three modes were also run by hand, with the host started first and with the joiner started first. Every process finished ten turns and exited with code 0.
- **Not built.** The turn timer, the pause-and-ask option, handing a seat to an AI, play between machines, sign-in, the naming check and the check that keeps Godot out of the core.

Counts are in [agent-effectiveness.md](agent-effectiveness.md), with the hours left blank for the user.

---

## Step 1: Port the Core (G2.2, G2.3 and G3)

**Goal:** Rebuild the complete game logic in `AgentWars.Core`, host-authoritative and multi-seat from the start, verified against the reference. By the end the core plays full matches headless.

**What you'll have at the end of step 1:** A headless C# engine that plays every map and rule option of 3.10.3 with any mix of human and AI seats, including all human or all AI, a verification suite that passes against the reference recordings, save and load, and a console runner that plays AI-only matches end to end.

**Source of truth:** The reference `doc/` suite first, then the reference code to settle ambiguity. Every ambiguity found becomes a correction in this repository's documents.

**Why the core before any real UI:** Agents iterate in a `dotnet test` loop in seconds. Presentation built on a verified core is built once.

### Slices

Work through these in order. The preview comes out after G3.6, and G3.7 and G3.8 follow it. A milestone may be several slices, and G3.5 will be many.

The reference's modules do not divide as cleanly as this table. Strategic turn code calls tactical battle code, for example, and a knockout ends agreements. When a slice needs code from a later milestone, port that piece early with its tests. Do not leave a silent stub.

| Milestone | Scope |
|---|---|
| G2.2 Data, shared geometry and guardrails | First, copy in the reference's generated packs and all its Python pipelines (see Map Data and Pipelines). Then the parts of the reference `src/shared` that the rest builds on: H3 resolutions and hex geometry, map extent and terrain cover rules, with their tests. pocketken.H3, checked against the G0.1 golden files. The naming contract and its check, the check that keeps Godot out of the core, and the notices check. The seat ceiling rises from four to six ([multiplayer-v1.md](multiplayer-v1.md), How Many Sides). GitHub Actions that build the solution and run its tests and checks on Windows and Linux for every pull request |
| G3.1 State, seats, turn lifecycle, maps and scenarios | Game state, the seat collection, the turn state machine, the random number interface with one generator for each purpose, as in the reference, and a replay version, map pack loading for the global and all regional maps, each with its own maximum number of sides, region-versus-region seeding, win rules and knockout |
| G3.2 Movement, fog and production | Standing orders, routes, terrain, fog per seat, control, production, caps, credits, fortifications, mercenaries |
| G3.3 Combat and air power | The full resolution order from embark to melee, missiles, air strikes and drops, ranged fire, head-on contact, sieges, bonuses, weather, infrastructure |
| G3.4 Sealift and airlift | Cargo slot edits, boarding orders, transport slots, going ashore by a move, Neutral transports. Carriers and transport loss came with G3.3. Done ([Outcome of G3.4](#outcome-of-g34)) |
| G2.3 Model calls and storage | The OpenRouter client with `HttpClient`: request construction, the per-seat key, cancellation, a reply body that is read in pieces (`stream: true` is never sent) and errors. The SQLite worker with one writer |
| G3.5 The hybrid AI | Pre-computation, the briefing generator, callbacks and overrides, the tool services, the response envelope, memory, operations, postures, campaigns and their lifts, the commander pool and its deadlines. Done ([Outcome of G3.5](#outcome-of-g35)) |
| G3.6 Commander messages and agreements | Messages between any seats, the humans' Public channel, the talk round, stances, agreements and their limits, propaganda. Done, except for the battle parts ([Outcome of G3.6](#outcome-of-g36)) |
| G3.7 Tactical battle rules | Multiplication, entry-side injection, beats, ranged and melee, exit mapping, AI-only battles, battle prompts; the multi-human battle rule chosen in [multiplayer-v1.md](multiplayer-v1.md). Done ([Outcome of G3.7](#outcome-of-g37)) |
| G3.8 Save, load, recording and statistics | **Built** December 17, 2026: the host's save format, loading in the console (`--load`) and the client (`load=`) with seats handed over or given back, the newest five automatic saves, the recorder and its full-detail switch, and the Sight cues option with its lines ([save-files.md](save-files.md)). Originally: the host's save format, rejoin from a save, the recorder. The per-turn statistics moved to G4.3 and are built there. The history of agreements, stances and postures that G4.2 built already exists in the match and its file, and the recorder extends it instead of building it again. Also the Sight cues match option for live matches, as Electron has it: while a client observes with Sight cues and fog both on, the host sends it the lines from each AI side's units to the enemies they could see when the side planned ([combat-rules-v4.md](combat-rules-v4.md)). **Built with G4.3** on December 21, 2026: the save and load screens, Continue, the list of saved matches, and the replay of the port's own matches |

Range perimeters and the panel text helpers are presentation logic, so they stay in G4.

### Map Data and Pipelines

Decided December 12, 2026: both move into this repository, as the first slice of G2.2.

- **Packs.** Commit the reference's zipped packs from tag `v3.10.3` to `data/generated/`, about 474 MB. Ignore the unpacked files, as the reference does, and add a script that unpacks them and checks their checksums. No single file is larger than about 5 MB, so plain git can hold them.
- **Pipelines.** Copy the terrain, regional, weather, naming and basemap pipelines into `tools/` with their tests, and change only what the new location requires. From then on, this repository's copies are the ones to edit. The reference stays read-only.
- **Notices.** Add the datasets' credits and terms to `THIRD-PARTY-NOTICES.md` in the same change ([licensing-and-data-v1.md](licensing-and-data-v1.md)). The repository is private today. Making it public (G8.3) is what publishes the packs, and the credits and EarthEnv's non-commercial term must already be in place by then.
- **Raw sources.** The data behind the packs is on the owner's machine in `F:\Data`. Look there first when something needs another resolution or mix of fields ([architecture-v1.md](architecture-v1.md), Raw Source Data). G2.2 copies the packs as they are and regenerates none.
- **Repository size.** Git keeps every version of a pack, so regenerate one only on purpose. Commit elevation tiles only after their format is settled.

Art that the client needs, such as origin flags, comes over in step 3 with the screen that uses it.

### Outcome of G2.2

**Outcome so far (December 12, 2026):** The data, the shared geometry and the guardrails are built. The hours and the verdict on the geometry are optional and wait for the user.

- **Data.** The 960 files of the reference's generated packs are committed with `SHA256SUMS`, byte for byte as at `v3.10.3`, and `tools/generated_packs.py` verifies, unpacks and zips them. The five Python pipelines are copied to `tools/` with their tests, changed only for the new paths and for the one call that used Node, and they pass. Notices for the datasets, the data tools, pocketken.H3 and NetTopologySuite are in `THIRD-PARTY-NOTICES.md`.
- **Hex geometry.** `AgentWars.Core/Geometry` wraps pocketken.H3 4.5.0.1 behind our own types, and the 18 golden files pass with none skipped. The library differs from h3-js in four functions, each fixed, and one h3-js bug is copied on purpose ([architecture-v1.md](architecture-v1.md), Hex Geometry as Built).
- **Distances across icosahedron faces.** One resumable search per origin in a bounded cache replaces the reference's three fallback caches. It agrees with the reference on every golden case that has an answer.
- **Terrain cover and map extent.** The cover rules and the map extent math (with `DrawReference` held by its owner instead of module variables) are ported with their tests. The Bering Strait box values come from running the reference at the tag.
- **Seats.** The shared seat ceiling rose from four to six. Each map's own maximum came with G3.1.
- **Guardrails.** The C# naming contract and its check, the check that keeps Godot out of every project but the client (error `AW0001`), a project reference table, the check that keeps the H3 namespace inside `AgentWars.Core/Geometry`, and the notices check are built and each is proved to fire.
- **Size and tests.** About 1,700 lines of geometry and terrain code, 320 of map extent, and 1,170, 330 and 1,350 lines of tests in the core, presentation and guardrail projects. The geometry passed its ported tests and the golden files. Nothing was compared with recorded turns, because none exist yet.
- **Pull request checks.** `.github/workflows/checks.yml` builds and tests on Windows and Linux. Its first run failed on both, because GitHub had a newer .NET SDK with an analyzer rule the development machine lacked. The flagged code is fixed, and `global.json` now fixes the SDK version.
- **Left for later.** The map loader, per-map side limits and every rule that uses the geometry (G3), regenerating any pack (after the parity gate), and the release check for Godot's and .NET's notices.

### Outcome of G3.1

**Outcome so far (December 12, 2026):** The core can load every map, start a match on it for two to six seats, and decide at the end of each turn who is knocked out and who has won. The measurements for Core 1 are under Relative Size, in Measured at Core 1.

- **Maps.** `GameMapLoader` reads the global map and all 23 regions straight from the committed zips into an immutable `GameMap`: classified terrain, features, home regions, birth countries and origin areas. Each map has its own maximum number of sides, six on the global map and one for each side group on a regional map, and a new match refuses a count outside two to that maximum. Weather, road and rail are not read yet ([terrain-pipeline.md](terrain-pipeline.md)).
- **Randomness.** `IRandomSources` gives one stream for each purpose, with seeded, unseeded and replay versions. The replay version has no recording to run with yet ([architecture-v1.md](architecture-v1.md), Randomness as Built).
- **State and starts.** `MatchState` and `MatchSetup.Create` resolve the seats, place the opening units, pick each unit's birth cell and decide opening control. Side codes are `h1` to `h6` and `a1` to `a6`, each numbered in seat order (decided December 12, 2026, [multiplayer-v1.md](multiplayer-v1.md)). [region-vs-region.md](region-vs-region.md) describes it.
- **Outcomes.** `HomeLoss`, `CityHexes`, `EndOfTurnRules` and `KnockoutConsequences` port the end of turn rules, and `TurnLifecycle` is the only code that changes a match's phase, turn number or result. Knockout consequences cover owner and control only. Standing orders, treasury, build queues, fog intel, AI memory and agreement limits come with the code that holds them, and the type's comment lists them.
- **No AI seats.** A test plays an all-human session of three turns with a commander that counts its calls, and the count is 0. No test reads a key.
- **Compared with the reference itself, not with recorded turns.** `reference/scenarios/` holds the 24 maps that the reference loads and the 35 matches it starts, exported by running its own engine. All 24 maps and all 35 starts match, hex by hex and unit by unit, with every birth field and the control map, and no case is exempt. A start has no turn in it, so this proves the start and nothing after it. One reference answer, the order of two equally distant hexes in Central Thailand, is kept as a named constant, which may go with the bug fixes of G8.2 ([region-vs-region.md](region-vs-region.md)).
- **Size.** About 6,350 lines of core code and 4,400 lines of tests in the core and host test projects, both including the comments that the rules require.
- **Ported tests.** The reference tests ported are the 16 of `endOfTurnOutcomeRules`, the 10 of `homeControlProgress`, the 8 of `tacticalBirthCountry`, the 5 of `initialFlexAirSlot`, the 5 of `unitBirthCellSelection`, the 3 of `endOfTurnOutcome` and the request, share, city hex and ranking cases of `victoryRules`, with the seat and home cases of `newMatchSeats`, the placement cases of `regionScenarioSeeding` and `initialPlacementSides`, and the home spawning case of `sideGroupSeed`. The beat limit and sight cue cases and the case that refuses two humans are left out, because the beat limit and sight cues are not built and several humans are allowed.
- **Left for later.** Combat between `BeginResolution` and `FinishTurn`, regenerating any pack (after the parity gate), and a playtest of five and six sides. G3.2 then added orders, movement, fog, the views and most of the other knockout consequences, and moved the host onto `MatchState`.

### Outcome of G3.2

**Outcome so far (December 12, 2026):** The core plays a whole strategic turn, and the host plays a real match on any map for human and AI seats in one process or several. At that point units did not fight, because combat belonged to G3.3 ([Outcome of G3.3](#outcome-of-g33)).

- **Rules.** Movement over land masses and sea with armor stops and sea access, routes over several turns, standing orders, fog of war for each seat, control, production with caps and credits, fortifications, mercenaries with payroll and desertion, and the knockout consequences are ported, except those for AI memory and agreements. `StrategicTurn` resolves a turn from standing orders and explicit moves. What differs from the reference is in [combat-rules-v4.md](combat-rules-v4.md), Differences From the Reference.
- **Compared with the reference itself.** `reference/strategic-rules/` holds the movement, route, production and whole-turn results of the running reference. Three exported matches (the global match with three AI seats, and `northern_america` with and without fog) play every turn, including every scripted move of every seat, to the same state. All 27 turns of the two recorded matches agree too, from the units left after combat and movement to the end of the turn. What these comparisons leave out is in [architecture-v1.md](architecture-v1.md), Limits of the Whole-Turn Comparison.
- **Seat edits and views.** A seat edits its standing orders, queues and hires, and each seat is sent a `MatchView` that holds only what it may see. A test strips what a view may show and checks that no other seat's unit ID is left. An unknown unit and another seat's unit get the same refusal text.
- **The host.** `HostedMatch` is the only class that changes the state, and the stub game is deleted with its types and tests. A human's Ready with a bad move is refused as a whole, an AI plan loses its bad rows one by one, and a knocked-out seat is not waited for. The socket line limit rose to 1 MB. Every hosted match is small, has fog on and ends when one side is left or the turn limit passes.
- **The console program.** `--map` and `--data` pick the map and the pack folder. A line that cannot be played ends with the usage line and exit code 2 before any large pack is read, and the two-process tests play `western_europe`.
- **Scripted play.** One shared plan marches infantry toward hexes the seat does not hold and keeps one hex building. It finds no move on islands such as the Caribbean, so the tests use `western_europe`.
- **Left for later.** The AI's own order rules and prompts, the match options of the host, the Pause on disconnect option, saving, and a playtest of five and six sides.

### Outcome of G3.3

**Outcome so far (December 12, 2026):** The core resolves a whole turn with combat for any mix of two to six seats, and the scripted seats of a hosted match fight.

- **Rules.** Missiles, air strikes with anti-air fire, air drops, ranged fire with return fire, head-on contact, moves and ferries, melee between any number of sides and sieges of fortified hexes are ported, with the die numbers from origin, terrain, weather and tech, rubble and infrastructure damage, and the loss of air units without a base. Every seat's explicit orders are merged with its standing orders in a fixed order, so the order in which a client lists them changes no die. What differs from the reference is in [combat-rules-v4.md](combat-rules-v4.md), Differences From the Reference.
- **Compared with the reference itself.** All 87 reference turns (27 recorded and 60 exported) match draw for draw through melee, and every die is equal. The 60 exported turns end whole in the same state, cargo and unit origins included, and the 27 recorded turns end as recorded with the recorded battle hex as an input. What this proves and what it leaves out, such as the recorded battles and the AI's operations, is in [architecture-v1.md](architecture-v1.md), Limits of the Whole-Turn Comparison.
- **Several humans, and five or six sides.** The reference cannot play these, so nothing compares them with it. Crowded random turns with three, five and six seats, human and AI, check that the state stays whole, that the order of rows changes nothing, and that no refusal or report tells a seat what it cannot see.
- **Reports and views.** A turn report holds only what its seat may know ([multiplayer-v1.md](multiplayer-v1.md), Fog of War and Views), and never the unit or hex of a hidden attacker. A view shows the carrier of a seat's own units and the current counts of damaged hexes the seat has explored.
- **The host.** A Ready and a commander plan carry a whole order set. A human's bad row of any kind refuses the whole Ready, and an AI's bad rows are dropped one by one. Every hosted match has low bonuses and starts in January until the host can choose ([multiplayer-v1.md](multiplayer-v1.md), Plans and Ready).
- **Scripted play.** Armor and ships fire at the nearest visible unit, air units strike from their own airports, and missiles launch at explored enemy cities. They do not ferry or drop.
- **Three reference bugs were kept for parity.** They concerned the origin bonus on regional maps, anti-air fire from a defender that was just destroyed, and air drops. G8.2 fixed them ([combat-rules-v4.md](combat-rules-v4.md), Reference Bugs Fixed in the Port).
- **Left for later.** Cargo orders and Neutral transports, which G3.4 then added ([Outcome of G3.4](#outcome-of-g34)), the AI's operations and the owners it spares (G3.5), tactical battles with the strike and return fire tests that need one (G3.7), and the host's choice of bonuses and starting month (with the client).

### Outcome of G3.4

**Outcome so far (December 13, 2026):** Every seat can load land units onto ships and air units and unload them, and Neutral's loaded transports unload or sail each turn. Everything that the reference can play is compared with results exported from it. Its human gives no boarding orders and it has no match with several humans, so only the port's own tests check those.

- **Rules.** A ship has 4 cargo slots and an air unit 2, infantry takes 1 and armor 2, and a ship loads only on the reference's boarding hexes (`CargoSlots`, `TransportHexes`). A **cargo slot edit** takes effect at once during planning, and a **boarding order** is part of the plan that Ready commits and is applied when the turn opens, before missiles. Both are open to every seat, where the reference's human only edits slots.
- **Going ashore by a move.** The two kinds of seat differ, as in the reference: a human seat unloads on a landing hex first, and an AI seat's move takes the unit off its carrier. The difference is in one method, `AshoreRules.MoveUnloads`, and is recorded in [multiplayer-v1.md](multiplayer-v1.md), Boarding and Going Ashore. An AI unit whose move was then refused stayed off its carrier, a reference bug kept until G8.2 fixed it ([combat-rules-v4.md](combat-rules-v4.md), Reference Bugs Fixed in the Port, item 4).
- **Neutral transports.** A loaded Neutral ship unloads on a landing hex or sails to one, and is deleted with its cargo when none has a route, as in the reference (`NeutralTransports`). A second reference bug was kept for how it measures distances, until G8.2 fixed it (item 5 there).
- **Compared with the reference itself.** `reference/sealift-rules/` holds 30 whole turns, 540 slot edits, 15 preparations of Neutral and 1,419 landing hexes. All agree ([architecture-v1.md](architecture-v1.md), Limits of the Whole-Turn Comparison). Crowded turns with three, five and six seats now hold boardings and loaded Neutral transports, and hosted matches with two human seats and an AI seat load, board and unload. Loading and boarding also run over a socket.
- **Scripted play.** Scripted seats do not use transports. Real use of them belongs to the AI commanders (G3.5).
- **Left for later.** The AI's operations that board and unload units, and the change of a too-long AI move into a march (G3.5), boarding inside a tactical battle (G3.7), and in the client the stack callout where a player picks slots (G4).

### Outcome of G3.5

**Outcome so far (December 14, 2026):** A model can lead an AI seat in a hosted match. The prompts, the tools, the reply, the memory, the operations, the postures, the campaigns and the consultation loop are ported. The host runs a consultation for each model-led seat while the humans plan, and the console names the models. How it works is in [hybrid-ai.md](hybrid-ai.md).

**No test or check calls a real model.** Every test that reaches the client uses a scripted server on this machine, and none reads a key.

**Two short matches were played by hand against a real model** on Western Europe, with `google/gemini-3.5-flash-lite`, for about 12 cents. The match file and the logs held no key.

- **Ten turns with one scripted human and two led seats** made 20 consultations of one round each, with 396,000 input and 23,000 output tokens. Every consultation finished with no repair and no failure. One round means that the model answered without calling a tool, although the tools were offered.
- **What the commanders did.** They set build queues, standing orders, postures and objectives, and their units moved, fought and took hexes. At the end the two led seats held 33 and 51 hexes, and the scripted human 26.
- **Three turns that consult every turn** also finished.
- **Not known from these runs:** how many rows of a reply were refused. The console logs the count and the causes since then, so the next run can show it.

What was built and checked:

- **What was compared with the reference itself.** `reference/ai-rules/` holds what the commanders are told and answer in four scripted matches. Every briefing and message of its 140 consultations matches, every tool answer matches, every reply is read and applied to the same tables, and the orders it builds are equal. The consultation loop replays all 140 with the scripted answers of the export and reaches the same requests and the same state, with one known difference on the islands match that is listed by name in the test. Its cause is a reference bug that the port does not copy ([combat-rules-v4.md](combat-rules-v4.md), A Reference Bug the Port Does Not Copy). The mandatory overrides, the subscriptions that fire and the table of events agree with the export, and a test for each reads the exported groups.
- **What only the port's own tests cover.** The host's session with a model-led seat (a plan is played, a failure keeps a tool's change, humans ready while the model thinks, a stop does not wait, a knocked-out seat is not consulted, no message holds a commander's text), the console options and the key rules, the deadline of the pool, five and six sides on the global map with a fake model, and that no prompt or tool answer names a hidden unit for three, five and six seats.
- **Reference tests left out.** Those that belong to the Electron screens and to messages and battles, and those that read TypeScript source text. The cases of `commanderPool.test.ts` about deadlines, cancelling and several seats are ported.
- **Kept as the reference has it.** The weight of a ran-out budget (an empty plan, counted as a success), `unit_arrived` never firing, `territory_changed` doing nothing and the tool counts of registry groups only. Whether a human may dismiss a loaded ship, which a commander may not, is a question for after the port ([multiplayer-v1.md](multiplayer-v1.md), Mercenaries and Hires).
- **Changed for several humans.** No prompt text had to change: the strategic prompts hold no word for "the player", and they name every other side as an enemy.
- **Left for later.** Messages, the talk round, stances and agreements (G3.6), tactical battles (G3.7) and loading a saved match (G3.8), all built since. [hybrid-ai.md](hybrid-ai.md), Differences From the Reference, lists what a led seat does differently.

### Points Settled in G3.5

Earlier milestones left these points for the AI commanders. All are settled:

- **A route that differs by one hex on the islands match.** It comes from the reference's cached pathfinding session, found by instrumenting the compiled reference. The exported tables do not say when the operations tick built that session, so the port cannot check a copy of the bug and does not make one. The result is a named exception in two replay tests ([combat-rules-v4.md](combat-rules-v4.md), A Reference Bug the Port Does Not Copy).
- **Two orders of one kind for one unit in an AI plan.** Settled for a model's reply: the last row of a unit counts for moves, ranged attacks, strikes, ferries, drops, missile launches and boardings, and each row it replaces gets a `Duplicate ...` reason (`ReplyDuplicates`). The port's `OrderRules.KeepLegal` keeps the first legal one for other seats and stays as it is.
- **AI operations.** The exported AI turns now match every table after the operations tick, cargo and standing orders included, and the recorded turns replay the tick with the operations that the recording held, with the cargo equal and no pair left over. The engine's own choice of what to launch is checked only by the exported turns, because the campaigns and postures of the recorded matches are not in the extract.
- **Owners that an AI spares.** `AutomaticFire` and the sweep skip the sides in a seat's spared list. Only a reply fills that list, so the list is written with the reply.
- **Dismissing a loaded ship.** A commander cannot, and its reply gets the reference's reason for the row. A human still can ([multiplayer-v1.md](multiplayer-v1.md), Mercenaries and Hires).
- **AI moves that are too long for one turn.** A model's move that is over budget becomes a march with its first step when the route takes two turns or more and the step is legal (`ExplicitMoveMarch`).
- **What a knockout clears.** A knockout deletes the seat's AI memory and takes the seat off the automatic-fire lists of the others. A knockout also ends the seat's agreements, which G3.6 added.
- **What the prompts say about battles.** The strategic prompts are the reference's text for a match with Offer tactical battles unchecked and AI-only battles set to None, and all 140 exported messages match. A few rule lines still mention a battle's budget and beats, as the reference's do. Checked against the reference: `tacticalBattlePromptPreference` appears at v3.10.3 only in two files of `src/renderer`, so Offer tactical battles cannot reach a prompt. A copy of the exporter that set AI-only battles to Balanced on the western_europe match wrote the same first prompt and request for all 36 of its consultations as the committed export.

### Outcome of G3.6

**Outcome so far (December 14, 2026):** Players and AI commanders talk. Any seat may write to any seat the rules let it, the humans have a Public channel while two or more of them play, the model-led seats talk before their orders, and AI commanders keep stances and make agreements within limits that the host seat can change during the match. How it works is in [commander-messages.md](commander-messages.md) and [ai-commander-prompts/talk-prompt.md](ai-commander-prompts/talk-prompt.md).

**No test or check calls a real model.** The talks of the tests are answered by a scripted server on this machine.

What was built and checked:

- **What was compared with the reference itself.** `reference/talk-rules/` holds what AI commanders say and agree on in four scripted matches. The port replays the 36 talk steps whole, with their 98 talks. All 106 consultations that follow a talk match character by character, and so do all 98 talk prompts, with their stances, agreements, limit notes and decisions. The recorded matches' agreements are compared too, and campaigns, operations and postures follow the pact rule of the reference.
- **What only the port's own tests cover.** Several humans and many sides: no golden match has more than one human or more than three other sides. `ManySidesDiplomacyTests` and `SeveralHumansTalkTests` build lineups of two to six sides with up to four humans, and prove that a commander's prompts hold only what it may know, that changing every hidden fact changes none of the prompts, views or messages a seat is given, and that the wording for one human is the reference's. `ManySidesMessageTests` plays six sides for six turns over both transports with a dropped player, a knockout, an option change and a model whose talk always fails, and compares what each client collected with what the table of readers gives it. A test across two processes checks that each player receives the other's lines.
- **Messages after the match.** After the match every player may read Public and every line to or from an AI, and the direct messages between humans too when the reveal option is on. Watchers read every line that involves an AI.
- **Changed for several humans.** Public, **Knocked-out players can message**, the reveal option, delivery at the start of the resolution, and the plural wording of the prompts. [multiplayer-v1.md](multiplayer-v1.md) lists them.
- **Reference tests left out.** Those about battle talk and battle truces, those that read TypeScript source text, and the Electron screens. [commander-messages.md](commander-messages.md) names what differs.
- **Left for later.** Tactical battles (G3.7, built since), loading a saved match (G3.8, built since), and the chat panel of the client, which G4.6 has built since. The host had everything the panel needed.

### Settled in G3.6

- **The campaign section of a seat with agreements.** Three consultations of the recorded match with fog on had a campaign section that differed from the port's: the seat with two non-aggression pacts (`opponent4`, with `opponent` and `opponent3`) has none on turns 9 and 11, and on turn 8 another seat's section (`opponent3`) has one more line, which names a pact. The cause was as expected: pact rules did nothing in the port. The reference's campaign skips the cities of pact partners and drops the section when no other target is in reach.
- **What was compared.** `PartnersOf` now reads the seat's own active non-aggression and ceasefire agreements from the state, while agreements are in play. All 12 consultations of turns 8, 9 and 11 of the recording were rebuilt from the recorded tables, and the port's sections matched the recorded ones: Campaign Objective, Best Options This Turn, Posture, Active Operations, Operation Options, Campaign Orders and Standing Order Status. That includes the missing campaign section on turns 9 and 11 and the pact line on turn 8. The committed extracts hold no stored campaign target, so `RecordedPactTests` checks the part they can: the recorded partners, and no plan for the seat with two pacts.
- **The recording's tactical battles** are not ported yet, so the comparison left their notes out of the turn notes. Nothing else about the sections differed.
- **What the system prompt says about messages.** With messages on, the strategic system prompt gains the block "Messages from other sides", the pact sentences of the campaign and operation rules, the agreement decisions field and paragraph, and the hold fire wording that follows the gates. A gate record built once for each prompt (`TalkGates`) holds the mode, the offered kinds and the sides a seat may write to. All 106 system prompts of the four exported talk matches are equal as text. The wording for several humans, which the reference lacks, is the port's own, and only its own tests cover it. The texts about battles are left out.
- **What the situation says about messages.** With messages on, the Messages section replaces Side Records: the threads of the last eight lines with the new mark, the stances, the records with the stance conflict, the agreements with their evidence, the contact lines for pacts and the stored hold fire list, then the caution. A consultation gets back the numbers of the lines it showed as new, which it marks as seen when it succeeds. All 106 situation texts of the four exported talk matches are equal as text. A defender that belongs to Neutral gets no fortification soak from a hex that another side controls, as in the reference: the odds in Best Options had it wrong after a knockout.
- **What an orders reply decides.** While agreements are in play, an orders reply may carry `agreementDecisions`: a list of at most 15 entries with a number, keep or break, and a reason of up to 160 characters. A bad entry, a repeated number and every entry past the limit each give a drop reason, and the rest of the reply is applied as before. A decision counts only for an agreement of the seat that is active now, and is stored after the posture, whatever tool groups are on. A consultation marks the messages it showed as seen when it succeeds and when its budget runs out. Its plan carries to the live state only those marks and the decisions it made: a decision on an agreement that ended meanwhile is dropped, and messages stored meanwhile stay new. All 106 consultations of the four exported talk matches ask, answer and store as the reference does. The port numbers hire orders for each seat, where the reference numbers them across the match, so the replay sets the seat's next number from the stored result. A reply that moves a ship that cannot reach its hex gets the one text of the AI check, and not the seaport text of the check for a human's order.
- **What the talk prompt says.** A talk is written from one input record that `TalkPromptReader` fills from the seat's view, its memory and the diplomacy gates: the sides with the seat's stances and the records of the war, the standings, the agreements with their limits, the held fire paragraph, the last plan, the recent turn notes, the broadcasts and the message threads. The sides the seat may write to are the active seats that the mode lets it exchange messages with, and Public is never one of them. In the human-only mode the system text names the human, or each of several humans. The system and situation texts of all 98 talks of the four exported matches are equal as text. The events that a talk step evaluates first change only callbacks and overrides, which no talk prompt reads, so the tests build the state from the tables before the step.
- **What a talk asks and gets back.** A talk is one call with no tools. The schema goes only to a model that supports it, an unreadable reply is silent with no second try, and the reply is read from the first opening brace to the last closing brace. A bad message, stance or agreement entry drops only itself and is counted. A talk ends as spoke, or silent with one of six reasons: abstained, failed, timed out, unparsed, cancelled and no recipients. One call has 60 seconds, the caller's token cancels it, and every exception becomes a failure that is logged by type only, because a transport error can hold a piece of the reply. One info line for each talk holds the seat, the turn, the counts, the cost and the time, and no message. `ModelCommander.TalkAsync` builds the prompt itself and abstains with messages off. The requests and results of all 98 talks of the four exported matches are equal: 85 spoken, 7 unread and 6 failed. The port counts the dropped agreement entries and does not name the rule of each, and it does not write the log lines of the call that the reference's observer shows.
- **How a round of talks is run and stored.** `TalkRound` starts every seat's talk together on the thread pool and waits for all of them or for 75 seconds, whichever is first. A seat that is not done then counts as timed out, its token is cancelled, and a late answer is dropped. A seat whose talk throws is failed. `TalkResults.Store` then writes each seat that spoke, in seat order: messages first, then stances, then agreements and the limit note. A recipient who is out, or whom the mode does not allow, is skipped, and with AI messages off no agreement is stored. The 36 exported talk steps stored with the exported draws give the 119 messages, 132 stances and 134 agreement entries of the reference, with the same tables and no draw left over.

### Outcome of G3.7

**Outcome (December 16, 2026):** The core, the host and the protocol play tactical battles. A hex that two sides still hold after the ranged phase can be offered to the humans who see it, and a human may start a battle from a contested hex during planning. Battles between two AI seats run on their own with the match's mode and beat limit, a human fights against a human, a model or a scripted commander, and a local observer readies the beats of an all-AI battle. The commanders' prompts, tools, replies, talk and truces have their battle forms ([ai-commander-prompts/tactical-prompt.md](ai-commander-prompts/tactical-prompt.md)). The match file holds a battle that is running.

**A real model was called once, by hand.** One short match on Western Europe, with no human and one seat led by google/gemini-3.5-flash-lite, was played with AI-only battles on. The first match (4 turns, 2 sides, seed 1) had no battle. The second (6 turns, 3 sides, seed 2) had two: one ended after 2 beats by elimination and one at the limit of 20 beats. The model was consulted 19 times with no failure and one reply with two refused rows (duplicates). No automated test calls a real model.

What was built and checked:

- **What was compared with the reference itself.** `reference/battle-rules/` holds placements, whole beats, exits, offers and marches of the running reference, `reference/battle-ai/` four scripted battles with what the commanders were told, answered and said, and `reference/recordings/battles/` the battles of the two recorded matches. The port replays them with the same draws in the same order. The battle prompts, briefings, replies and talk prompts equal the reference's text for those cases.
- **What only the port's own tests cover.** Several humans in one match, a human against a model-led seat, two battles in one turn, a human's Ready that survives another's battle, a slot edit and every kind of order over both transports, and a party that drops and reclaims its seat.
- **Changed for several humans or for the port.** [combat-rules-v4.md](combat-rules-v4.md) lists them under Tactical Battles in the Port: the battle id, one battle from planning per human per turn, human against human, the public sides, AI seats that plan again after a planning battle, and the watchers.
- **Reference bugs copied at the time.** Items 11 to 13 of [combat-rules-v4.md](combat-rules-v4.md), Reference Bugs Fixed in the Port. G8.2 fixed them.
- **Reference tests not ported one by one.** Some of the reference's cases of prompt sections and variants that the four recorded battles do not reach: the reference's `possibleUnitActionsTacticalInfraApproach` and `tacticalPromptSectionParity` cases, and the battle cases of `coachingText`, `envelopeContract`, `variantConformance`, `consultationContract`, `consultPromptParts`, `sectionHeadings`, `promptContracts` and `envelopeJsonSchema`, and of the talk prompt, talk text and diplomacy rule text tests. The recorded battles compare those texts whole, and the port's own builder tests hold the rest.
- **Left for later.** Watching another player's battle, the beat timer and the screen for a paused battle, which go to the multiplayer milestone, and replaying a battle's beats with the P key, which the replay of the port's own matches leaves out. The beat notes, the battle talk and the stored beats, which G3.8 has put in the match file since. A real model's play of a battle across many seeds, which waits for the tuning pass.

### How the Core Is Checked

Three checks, in the order they become available:

1. **Ported tests.** The reference has about 730 test files, all for its engine and shared code. Port the ones that cover a slice with that slice, unchanged in meaning. Leave one out only with a recorded reason, such as a test that reads TypeScript source text or checks an Electron detail.
2. **Golden data.** pocketken.H3 must match h3-js on every golden case, or each mismatch needs a verified workaround.
3. **Recorded and exported turns.** The port must reach the results of the two recorded matches in `reference/recordings/` and those exported from the running reference in `reference/strategic-rules/`, `reference/combat-rules/`, `reference/sealift-rules/` and `reference/ai-rules/`. Where a slice has neither, say that it passes its ported tests only. Do not report it as matching the reference.

Compare movement, control, production, casualties, infrastructure and briefing text exactly. A recorded turn is compared whole, from its orders to the intel refresh, with the recorded battle hex as an input.

Briefings without battles are compared whole, character by character, and so are the messages and agreements of the talk matches since G3.6. The parts about battles are compared at Core 4. The briefing comparison is the single most important check: AI behavior depends on it, and drift there is invisible in play.

**Several humans.** The recordings have no human seat, and the exported matches have at most one, so they cannot check the rules that change for several. Write tests for those from [multiplayer-v1.md](multiplayer-v1.md). With one human seat or none, briefings and prompts must match the reference exactly, including its wording for "the player." Use the new wording only when a match has more than one human.

**Five and six sides.** The reference stops at four, so these matches have no recordings either. Test them against the rules for any number of sides, and never let them change a result or a prompt for two to four.

**No AI seats.** No slice may assume that a match has an AI commander or a key. From G3.1 on, the test suite plays an all-human match with scripted players, with no key set, and fails if anything tries to call a model.

**Learning focus:** Where C# formatting and culture settings silently change briefing text (number formats, table padding, line endings).

### Core Parity Gate (G3)

**Status: passed on December 19, 2026,** which ends step 1. [parity-gate.md](parity-gate.md) holds the evidence for each criterion, the known mismatches with their reasons, and what has not run yet.

The six criteria:

1. The verification suite passes for every turn of the recorded matches and every exported result, or each remaining mismatch is documented and explained.
2. pocketken.H3 matches h3-js on the golden set, or every mismatch has a verified workaround.
3. The console runner completes AI-only matches on the global map and at least five regional maps with two to four sides. They also complete with five and six sides on the global map and on one regional map that allows six. Scripted commanders must finish all of them first. The final run uses a real, inexpensive model on the user's limited key, after the user's go-ahead, and includes one six-sided match.
4. A match saved at any point, including mid-battle, reloads and finishes with the same final state as an uninterrupted run, with AI replies replayed from the consultation log.
5. All-human matches finish with every number of scripted players from two to six on the global map and on one regional map that allows six, with no key and no model call.
6. With the real game state, a three-seat match runs over the socket transport and no client receives another seat's hidden state.

**What the gate changes.** The C# engine is first authority on the rules, and prompt tuning may resume. The reference bugs that the port copied stayed until G8.2, so that builds remained comparable with the reference while the client was built. G8.2 has fixed them.

**What comes next:**

- **The pull request checks** run on the gate's branch before it merges. The full test suites passed on the development machine on December 19, 2026.
- **The checks that the network work touches** run again when the gate's branch and the network play branch (G6.1) are both merged. The branch that merges second runs them ([parity-gate.md](parity-gate.md), What to Run Again).
- **The rest of G5** goes on. G5.1 and G5.2 were built before the gate was declared, beside the core's last work.

If a criterion fails in a later run, fix it before any more G5 work.

---

## Step 2: Prove the Map (G2.4)

**Goal:** Settle the one part the reference cannot answer. Its map is flat, so nothing in it shows that tilted 3D relief is readable, fast enough and accurate to click.

**Runs alongside step 1.** It needs the hex geometry from G2.2 and the existing map packs, and none of the rules. It uses made-up units and territory.

### Milestone G2.4: The Map

**Build:** One regional map and the global map in the tilted 3D presentation chosen in G1.2, from the existing generated packs plus elevation. The design is in [architecture-v1.md](architecture-v1.md), Map Rendering.

- **Elevation.** A new step in this repository's copy of the basemap pipeline that writes elevation tiles for these two maps from GMTED2010, at a strategic level and a battle level. Measure the size of both. The source files are about 30 GB in `F:\Data\gmted2010`, outside the repository, so the step takes their folder as an argument. Their grid is about 230 m, so tiles finer than zoom 9 would add no detail.
- **Relief.** Grid meshes raised by a vertex shader, with the exaggeration as a live setting. Find the Default for each map scale, then check Off (true heights) and High (twice the Default).
- **Cells.** Hex borders, territory tint and fog from a per-cell state texture or equivalent, drawn on the raised surface. (Since December 13, 2026 the client's target is the reference's territory borders instead of the tint.)
- **Picking.** Click selection against the raised surface, from the CPU copy of the heights.
- **Tokens.** One token and one stack that hover over the relief, on flat and on steep hexes.
- **One battle.** Cut a battle heightmap from the battle tiles for one steep hex, and draw it.
- **Projection.** Compare Web Mercator with one compromise projection, and record the choice. The elevation tiles do not depend on it.
- **One trial export.** Export the map build for Windows and start it outside the editor. It is the first Godot export of a `net10.0` project, and G8 is too late to find out that it fails.
- **Every map.** After the user accepts the map, run the elevation step for the other 22 regional maps and commit the tiles.

Terrain hints are represented by one instanced placeholder (trees), to measure their cost. No hint art, no token art.

**Hypothesis:** The map reads at a glance at every zoom level, and relief doesn't hide tokens, borders or tint at any camera rotation, on Default or High. It holds 60 frames per second on the development machine: the global map at its widest allowed zoom, and a regional map or a battle with every hex on screen. The camera stops before the east and west ends of the world could show, so the whole global map is never on screen at once (the user decided this on December 12, 2026). Selection agrees 100% with the golden `latLngToCell` values for points more than one texel from a cell boundary. The 180° meridian draws correctly (the reference still has two Known Deviations there).

**If relief fails:** lower the exaggeration and the mesh detail first. If it still hides information or misses the frame rate, keep the tilted camera over a flat map, which is the plainer 3D look the plan already accepts.

**If projection or picking fails:** stop and ask the user. These decide the tile format and the client's input, so do not work around them quietly.

**Anti-pattern warning:** This is a map for one game, not a terrain engine. Try the simplest mesh before adding levels of detail or a terrain plugin.

### Map Check

Step 2 ends when:

1. Selection and overlay agree 100% with the golden cell IDs on the sample set, picked on the raised surface. Points within one texel of a cell boundary do not count.
2. The frame rate target in the hypothesis above is met.
3. The user has used the running map and accepted its look, its Default exaggeration and its projection.
4. Routes, borders and selection draw correctly across the 180° meridian.
5. The exported Windows build starts and shows the map.
6. The elevation tile format is recorded, and the tiles for every map are built and committed.

### Outcome So Far

The map proof is built, measured and accepted by the user, and every point of the Map Check is met as of December 12, 2026. The check that joins the map with model calls and saves, below, passed on December 12, 2026, once G2.3 was built.

| Map Check point | State |
|---|---|
| 1. Selection and overlay agree with the golden cells on the raised surface | **Met.** On both maps in Miller, at Default and High, every ray that counts hit the right cell. The numbers are below the table |
| 2. The frame rate target | **Met on the development machine.** On the finished map the highest 99th percentile of any view is 13.2 ms, against 16.7 ms, for the global map, Western Europe and Eastern Europe at Default and High and for two battles ([architecture-v1.md](architecture-v1.md), Measured Frame Times). It was missed at first and fixed with a shorter shadow distance |
| 3. The user has used the map and accepted its look, Default exaggeration and projection | **Met.** What the user accepted is below the table |
| 4. Routes, borders and selection draw correctly across 180° | **Met.** A route crosses 180° with no jump, borders and a selection draw on both sides, and no end of the world shows. The user accepted how it looks. Australia and New Zealand and Eastern Europe, which cross 180° (Eastern Europe is almost a full turn wide and holds the pole), draw whole in screenshots |
| 5. The exported Windows build starts and shows the map | **Met.** The export, copied outside the repository, drew both maps and measured Western Europe. It now carries every map |
| 6. The tile format is recorded and the tiles of every map are built and committed | **Met.** The format is recorded ([tools/basemap_pipeline](../tools/basemap_pipeline/README.md), Elevation Packs). All 24 maps have a pack, 457 MiB in all, and a test opens every pack and checks every strategic hex center against its tiles |

The hypothesis holds on what was measured.

**What the user accepted.** On December 12, 2026 the user tried the running map and accepted:

- The Default exaggerations: 30, 15 and 10 on the strategic map, and 3.5, 2 and 1.5 in battles.
- The Miller projection. The Web Mercator display projection was then removed.
- The tile zooms.
- The widest zoom of the global map, its visible north and south edges, and the drawing across 180°.
- The fixed camera tilt of 55 degrees.

The user first asked for hex edges that are less transparent and not jagged, and for bolder colors. Both were changed, and the user accepted the new look the same day.

**What the picking check covered.** It left out 1 of 1,766 points on the global map and none of 2,469 on Western Europe, for being within one texel of a cell edge. The poles are among the points checked. At least 93% of the tilted rays were kept, and the rest were stopped by a ridge before their point ([architecture-v1.md](architecture-v1.md), Heights on the CPU).

### Check Before Step 3

When G2.3 and G2.4 are both built, run a model consultation and a full save while the map's camera pans. No frame may exceed 100 ms. A scripted server that sends a reply slowly, in pieces, can stand in for the model.

**Result (December 12, 2026): passed.** `python -m tools.measure_busy_map` starts a model server from the Python standard library on a loopback port and runs the client with `measure` and `busy` on the global map and on Western Europe. Two loops run in the client, both on the thread pool:

- One sends chat requests of about 60 KB and reads a reply of about 64 KB that arrives over about two seconds.
- The other stores the state of a six-seat match and saves a copy of the match file, about twice a second.

On an NVIDIA GeForce GTX 1060 6GB at 1,920 by 1,080, the worst frame of any of the six views was 15.3 ms, with 2 to 3 finished calls and 8 to 9 finished saves in each five-second view and no failure. The exported Windows client passed too, with a worst frame of 12.3 ms, so SQLite's native library is in the export. Step 3 starts with G4.1, beside the rest of step 1.

If a later run fails, find the work that runs on Godot's main thread and move it off. Client work does not go on until this passes again, because every screen would inherit the stall.

---

## Step 3: Build the Client and Release It (G4 to G8)

**Goal:** Turn the verified core and the accepted map into a game people can download and play together.

The phases below run in order, except for the parts that The Preview Release takes first: G4.1, G4.5, G4.2, G8.4, G7.4, G4.6 and G8.5. Each phase ends with a build the user can play and review.

**How the client is checked.** The reference's renderer has no tests of its own, so the client has no automatic answer key like the core's. Use four checks instead:

- **Ported tests** for the presentation logic in the reference's `src/shared`.
- **The UX documents,** requirement by requirement, for each screen.
- **Running the game:** the load check, the engine's output, and screenshots of every finished screen side by side with the Electron build's. Differences are fixed, or listed with a reason in the element's document. The mockups are the comparison only for what the Electron build does not have.
- **The user,** who plays the build at the end of each phase.

---

## Step 3: Client Parity (G4)

**Goal:** Make the core playable in Godot, with an interface that looks and works like the reference's, adapted for the 3D map and Godot ([ux-specification.md](ux-specification.md), The Interface Matches the Reference). The G1 design adds what the reference does not have.

**What you'll have at the end of G4:** The complete strategic game playable single-player in Godot, with the console, chat panel, charts, replay, save and load, and the end-of-match screen. Then the Build and Forces tabs, which the reference only has as placeholders.

**Critical prerequisite:** The client needs a large part of the reference `src/shared` as presentation logic: the renderer imports about 207 shared modules directly, about 39k lines. Much of it is also used by the engine and arrives in step 1. Port the rest as plain C# in `AgentWars.Core` or a presentation library with no Godot reference, so it stays testable.

**UX documents:** Write each element document in `doc/ux/` just before its screen is built, following [ux-specification.md](ux-specification.md).

- **At the start of G4.1:** `ui-style-guide.md`, with colors for six seats and the numbered flag that goes with every name, and the five cross-cutting documents (modes, selection, input, order lifecycle and notifications), because every screen depends on them.
- **In each G4 milestone:** the documents for the elements in its scope.
- **In G5:** the three tactical battle documents (entry markers, battles list and battle controls) are written ([ux/tactical-entry-markers.md](ux/tactical-entry-markers.md), [ux/tactical-battles-list.md](ux/tactical-battles-list.md), [ux/tactical-battle-controls.md](ux/tactical-battle-controls.md)).

| Milestone | Scope |
|---|---|
| G4.1 Map, units, orders and turn flow | **Built.** The map scene driven by seat views, with the relief of every map, territory, unit coins, marks, the minimap and the relief setting. Every order mode but loading and boarding, Ready, and resolution playback. Solo matches and Observe, where every seat is AI. The top bar, the console with its Orders tab, the selection panel, the stack callout, Settings, the map toast for errors, origin flags, the new-game and loading screens, and the knocked-out and match-over dialogs. What was checked and what is left over is below |
| G4.2 Console, panels and dialogs | **Built** on December 14, 2026. What G4.1 leaves of each: the other console tabs, build popups, the Transport tab of the stack callout, the title screen, the new-game screen's commander settings, the history of the AI sides' agreements, stances and postures that the host sends every human and the client keeps for the charts milestone, keys and map preview, the full Settings (its Match tab with the match's options, and the rest of its This computer tab), the game menu, tooltips, the rest of the notifications, turn summaries, production labels, weather and tech icons on the map, the minimap's tabs, the legend, and the two chimes. It also built the host's side of the console: starting a match with chosen options, names, models and keys, starting and stopping AI planning, cancelling a commander, changing commanders, tool groups, match options and rules during a match, and each commander's status, cost and activity ([hybrid-ai.md](hybrid-ai.md), Start, Stop and Changing a Commander). Knocked-out players can message and Reveal direct messages after the match are read-only on the Match tab, and the multiplayer lobby lets the host set them before the start (G6.1) |
| G4.3 Charts, replay and results | After the preview: the charts dialog and relationship graph and the per-turn side statistics they read (**built** December 16, 2026, and the charts open over an Electron recording in its replay), the full end-of-match screen (**built** December 16, 2026: the standings of every side and the model cost), and the replay of the port's own matches, built on the recorder ([save-files.md](save-files.md)), and the save and load screens, with Continue and the recent games (**built** December 21, 2026: Save game…, Load game… with its list of saved matches and Browse…, Continue on the title screen, and the replay of a running or finished match with P and Playback… over the turns of the world map; **built** December 22, 2026: the replay of the beats of the open battle with P inside it, and Load game… for the host player of a match between computers, which opens the saved match in a new lobby, [ux/save-and-load.md](ux/save-and-load.md) and [ux/replay-panel.md](ux/replay-panel.md)) |
| G4.4 Build and Forces tabs | **Built** on December 16, 2026. New work, not reference parity: the side-wide Build tab ([ux/build-tab.md](ux/build-tab.md)) and the Forces order of battle with Next idle unit on the N key ([ux/forces-tab.md](ux/forces-tab.md)) |
| G4.5 Electron match replay | **Built,** right after G4.1, for the video: open an Electron `.agentwars` recording and replay its turns on the 3D map. What was checked and what is left over is below |
| G4.6 Chat panel and simple results | **Built** on December 15, 2026, before the preview: the chat panel where a player writes messages, and a plain end-of-match screen that G4.3 later replaces with the full one. Its section is below |

**What was checked in G4.1:**

- **Against the Electron game.** Every finished screen was compared with it, except the toast and the knocked-out and match-over dialogs, which were only checked against its style sheets. Each difference that stays is in the Known Deviations of its document.
- **In real matches.** Both dialogs have been seen on the screen in matches that were played. Only tests cover Un-ready, which needs a second human, and a unit that leaves sight during playback, which nobody has watched yet.
- **Frame times.** The 99th percentile of the global map with six sides is at most 14.9 ms wide, 12.7 ms middle and 10.0 ms close in four runs, against a target of 16.7 ms. Earlier runs had single frames of 40 to 100 ms, which the last runs did not repeat, and their cause is not known. The global map takes about 1.9 GB of memory ([architecture-v1.md](architecture-v1.md), Measured Frame Times).

**What G4.1 leaves over, and where it went:**

- **To G4.2, done:** hex tooltips, the stack callout's Transport tab, and the rest of the panels that G4.1 started.
- **To the short visual pass (G7.4), done:** the coins' edge and stem, place and city names, coastlines, national and state borders, roads and railways.

**Before G5 and G6.** In G4 there are no battle screens yet, so a battle that would be offered is settled by strategic dice, as when a player declines one in the reference. From G3.7 on, AI-only battles run in the engine without a screen when the console turns them on. With G5.2 a match with a human seat offers that human its battles, and AI-only battles stay off unless an observer turns them on. The title screen hid what did not work yet: Host and Join until G6.1 built them, and Continue and Load game until the save screens of G4.3. In a match, what was not built (Save, Load, Playback and Help) showed disabled, with the tip that it is not available in this version (the user's decision of December 14, 2026). G4.3 built Save, Load and Playback, and only Help still shows disabled. Watch a recording opens Electron recordings from G4.5 on.

**Keys.** Commander keys are first typed in G4.2, so they are stored safely from then on, not from G8. On Windows a typed key is encrypted for the current Windows user and kept in a file of its own. On Linux and macOS it stays in memory only until those versions ship, so a key is never saved as plain text (the user's decision of December 14, 2026). Keys never go into a save, a recording or a log. The tests on the Windows and Linux check machines cover what each platform keeps, and the release checklist holds the checks by hand for macOS and for another Windows user.

**Commanders without a model.** An AI side without a model or a key is played by the built-in scripted commander, and the question before such a start says so. Electron lets such a side's units follow their standing orders. The user chose this on December 14, 2026, and [ux/opponent-tab-commander.md](ux/opponent-tab-commander.md) and [hybrid-ai.md](hybrid-ai.md) record the difference.

**What was checked in G4.2:**

- **In real matches.** The console tabs, the popups, the title and new-game screens, the minimap's tabs, the legend, the tooltips and the map layers were seen on the screen in matches that were played. The message window and the Reports entries of the commanders were seen with made-up words, because no model-led commander answered on the screen.
- **Against the Electron game.** Each element document lists the differences that stay, with the reason, under Known Deviations.
- **Frame times.** The 99th percentile of the global map with six sides is 15.0 ms wide, 12.2 ms middle and 10.1 ms close (15.6 to 16.9, 13.1 to 13.4 and 10.6 ms with the visual pass merged in), and `tools.measure_busy_map` passes on the global map and Western Europe. With the production layer on, the first measurement was over 200 ms, because the inspection layer's labels changed their text on every frame. That is fixed. With the visual pass merged in, the layer's wide view is still about 1 ms over the 16.7 ms target, and the first time the layer is shown one frame stalls for about 200 ms while its labels are made ([architecture-v1.md](architecture-v1.md), Measured Frame Times). Both are under Known Issues below.
- **Tests.** The models of the panels, the message window and the reports, the host's commander controls and feeds of words and relations, and the size of every message. No test calls a real model, and every key in a test is made up.

**What G4.2 leaves over, and where it went:**

- **How to play** in the game menu and **the Help** of the top bar, to G8.3, which writes the port's own play documents that they would open. Done: both open [how-to-play.md](how-to-play.md) on GitHub in the web browser, and the page shows "not found" until the repository is public.
- **The legend's theme list,** left out. Since December 22, 2026 the port has several map palettes, and the Map palette setting of the Settings tab chooses one, so the legend shows the chips of the palette in force and lists no themes ([ux/terrain-legend.md](ux/terrain-legend.md)).
- **Place names on the map,** to the short visual pass (G7.4), done. Since the merge the names keep clear of the hex codes, production labels and status icons, holding T hides the city names, and a dice chip hangs under its coin's lower rim.
- **Sight cues and loading,** built in G3.8: the option and its lines, and `load=`. The screens for loading are built since ([ux/save-and-load.md](ux/save-and-load.md)).
- **The console's Build and Forces tabs** were left to G4.4 and are built. Its **Players tab,** built with G6.1 for a match between computers, stays shown disabled in solo play ([ux/console.md](ux/console.md)).
- **The game menu's entry icons,** done in G7.1 ([ux/game-menu.md](ux/game-menu.md)).
- **What a person must try,** because an agent cannot: whether the two chimes sound pleasant and loud enough, a real model with a real key, the key file after signing in as another Windows user or after an administrator resets the password, the system's file dialog behind "Watch a recording…", and the look of each new panel beside the running Electron game where no copy was at hand.

**Known issues.** These are known in the built client, and the preview's README lists the ones a player can notice:

- **The Production layer on the wide global view** is about 1 ms over the 16.7 ms target, and the first time the layer is shown one frame stalls for about 200 ms while its labels are made ([architecture-v1.md](architecture-v1.md), Measured Frame Times). No milestone has it yet.
- **Ferry routes are drawn as roads,** also across the sea, because the road pack keeps them as roads. Electron draws the same rows, so this is kept as it is ([ux/map-surface.md](ux/map-surface.md)).

**Hypothesis:** A playtester who knew the reference build finds every function they used, and nobody reports modal lock-in.

**Learning focus:** Godot `Container` layout, `Theme` resources and keeping UI code thin over seat views. Compare agent effectiveness on UI with the core port; this is where Godot versus web will show.

### Milestone G4.5: Electron Match Replay

**Built** (December 14, 2026). The client opens an Electron recording from the new-game screen or with `recording=`, and plays it with the panel described in [ux/replay-panel.md](ux/replay-panel.md). That document's Known Deviations list every difference from the Electron replay.

The Electron build's replay computes nothing. Its file holds the state at the start of every turn and the result of each turn, and replay shows them. The port reads the same records and shows them on its own map.

**What it covers:**

- **A reader for `.agentwars` files** of the reference's version, and of later Electron releases that keep its format, opened read-only and never changed. It sits apart from the port's own match files, whose format stays different. It turns the recorded states and turn results into what the map scene already draws. The scripts in `reference/recordings/` show how the records are laid out.
- **Playback:** play, pause, step forward and back, go to a turn, and the turn number on screen. Movement and combat use the resolution playback from G4.1. The replay of the port's own matches (G4.3) uses the same controls, and is built.
- **Timing close to the Electron build's,** including its half-second hold on each turn, so the two films are easy to line up by turn.
- **The view of every side,** as the Electron build shows a finished match or one with only AI seats.

**What it leaves out:**

- Playing on from an Electron save. The commanders' memory, agreements and operations would have to come over too, and the two matches would still drift apart, because a model answers differently each time.
- Recorded battles beat by beat. A live match shows its battles to an observer (G5.1) and to the player who fights one (G5.2), and replaying recorded battles is left for later work, by the user's decision of December 23, 2026.
- Charts and the commanders' messages, which come with their own screens.

Recordings hold the prompts and replies of the commanders. The reader does not load or log them, and no recording is committed.

**Done when** both recorded matches play from the first turn to the last, and on every turn the units, territory and damage match the file. A recording that reaches the end of its match shows who won.

**What was checked:**

- **Every turn of both recorded matches.** `WholeRecordingTests` compares the units, territory and infrastructure with the file's own tables, and the committed extracts of both do the same on every pull request. Both matches also play from the first turn to the last in the client.
- **The end of a match.** Neither recorded match has an end, so sample recordings built from the extract show a winner and a match that no side won.
- **Frame times.** The global map meets the 16.7 ms target in every view but one. Without fog its wide view has a 99th percentile of 22 to 24 ms, from about four of 360 frames where a turn changes ([architecture-v1.md](architecture-v1.md), Measured Frame Times).

**What it leaves over, and where it goes:**

- **To G4.2, done:** the "Watch a recording…" button is on the title screen, and an observer's Forces number no longer counts other sides' mercenaries ([ux/top-bar.md](ux/top-bar.md)). No test drives the system's file dialog, so a person tries it there.
- **To G4.3, done:** the standings under the result.
- **To G7.1 and G7.2:** the slow frames where a turn changes. G7.1 made the infrastructure glyphs and the marks change only where a hex changed, and left the target unreached: the replay's restart and each view's first frame (about 100 ms at the closest view) remain. G7.2 warms the coin pool up behind the loading screen, which changed no measured slow frame or start time beyond the noise, and left the per-turn board changes as they are (see [architecture-v1.md](architecture-v1.md), A recording that plays).
- **When one is available:** a real recording of a regional match or of one with six sides. Only built files were tried.

**To film the same match in both games:**

1. In the port, start the client with `recording=<file> recording-turn=1` ([AGENTS.md](../AGENTS.md), Running the Map), and press Play.
2. In the Electron game, load the same file. Leave "Start the next turn when every commander is ready" unticked, and press neither Start on the Commanders tab nor Ready, because either one plays the match on and calls the models.
3. A recording that stops inside a battle opens in that battle. Choose Exit Battle and then Ok, because replay inside a battle shows only its beats.
4. Press P, then Rewind, then Play. Turn updates and the commanders' messages open while it plays, and the port has neither.
5. Line the two films up again at the start of each turn. A turn of the Electron replay lasts 0.3 to 0.5 s longer.

### Milestone G4.6: Chat Panel and Simple Results

**Built** on December 15, 2026. The last client milestone before the preview. The host already sent everything the panel needs ([Outcome of G3.6](#outcome-of-g36)), so nothing changed in the host, and the core changed once: a finished match's view now carries each side's city-hex count in every match, so the shared-first-place line can name the number.

**What it covers:**

- **The chat panel,** bottom right, where a player writes messages ([ux-specification.md](ux-specification.md), Chrome). Public is the first tab while another human is in the match, then one direct-message tab for each other seat, human or AI, each with an unread count. A staged line reads "sent when the turn resolves", can be changed or cancelled until then after taking Ready back, and is refused with the texts of [commander-messages.md](commander-messages.md), Who May Write. The panel shows the lines the host sends and filters nothing, and it is read-only for an observer and for a knocked-out player unless Knocked-out players can message is on. Its document is [ux/chat-panel.md](ux/chat-panel.md).
- **A simple end-of-match screen,** in place of the match-over dialog of G4.1: the reference's new-game panel with its Result section, heading and result line ([ux-specification.md](ux-specification.md), Match Over). The full screen of G4.3 added the standings.

**What it leaves out:** the lobby's chat and the knocked-out options in the lobby (G6.1), and, until G4.3, the replay of the port's own matches, which is built now. The message window and the Message entries of the Reports tab are already built (G4.2).

**Done when** a player writes to an AI commander in a played match and the line arrives when the turn resolves, the Public and human tabs pass their tests (the client cannot join another's match before G6.1), and a finished match shows the simple results screen.

**What was checked in G4.6:**

- **By tests.** The chat model has tests for the tabs and who may write to them, what each tab holds, unread counts (a line between two AI sides counts in both tabs, and a restart counts nothing), the order of the history and the staged lines, the size and band width, the visibility rules and the draft echo, with the cases for two humans and two AI sides. The result lines have tests for each ending, the shared first place and the date line, and the Core view test covers the city-hex counts of a finished match.
- **By eye.** A match played in the client (Australia and New Zealand, three sides) showed the panel folded and unfolded, the tab row (and its wrap with six sides on the global map), a line staged to an AI side with the "Sent when the turn resolves." caption, Edit putting the text back in the field, cancel, one staged line per side, and the line arriving in the history once the turn resolved, with the panel hidden while the map toast showed. An observer saw the panel read-only with the "Messages" title. The panel's width followed a drag of its grip.
- **The result screen by eye.** Two observed matches on Western Europe with three sides and a 20-turn limit, started and pictured through a temporary change to the launch code, ended on their own and showed the result screen: one opened it over the map, and in the other the new-game screen, opened over the match a few turns earlier, switched to the result. Each showed the winner's heading, no close control, the RESULT section above MAP with the date line and the flagged result line, and New game on the button, with the chat panel hidden.
- **Covered without a second human.** A Godot text field takes Shift+Enter as a new line, and a model test covers another human's Public and direct lines landing in their tabs.
- **Not yet by eye.** The tooltips of the disabled controls while Ready (a solo seat is never Ready for long) and the staged list's scrolling were not driven, a seat that plays to the end was not seen, and the Electron screens were not compared side by side.

**What it leaves over:**

- **The lobby's chat** comes with G6.1, and the panel cannot be tried with two humans before it.
- **The ` (battle)` marker** on a message sent in a battle shows to its readers. A message that the player writes during a battle goes out with the next beat and carries the mark ([ux/chat-panel.md](ux/chat-panel.md)).
- **Known differences** from the reference's panel are listed in [ux/chat-panel.md](ux/chat-panel.md).

---

## Step 3: Tactical Battle Presentation (G5)

**Goal:** Present the tactical layer, whose rules already run in the core from G3.7.

| Milestone | Scope |
|---|---|
| G5.1 Zoom transition and battle rendering. **Built** for AI-only battles that an observer watches | The battle in the same tilted 3D camera, over a battle heightmap cut from the battle tiles, battle footprint, sub-units, entry sides, the force bar, beat playback |
| G5.2 Battle interaction and AI play. **Built** for one human on each client | The Fight or Ignore list and the markers, beat orders, ranged targeting, cargo edits, hex tips, Ready, exit, a report of each beat and an end summary, and the Ready that the game presses after a battle. The ending of a battle between two humans, watching another player's battle, the beat timer and the paused screen go to the multiplayer milestone, and the replay of a battle's beats, which the match recorder made possible, is built ([ux/tactical-battle-controls.md](ux/tactical-battle-controls.md), [ux/tactical-battles-list.md](ux/tactical-battles-list.md), [ux/tactical-entry-markers.md](ux/tactical-entry-markers.md)) |

**Hypothesis:** A tactical battle feels different from strategic resolution while keeping the plan-commit-resolve rhythm.

Playtesters used tactical battles in the reference build (confirmed December 12, 2026), so this phase stays ahead of networked play.

---

## Step 3: Networked Multiplayer (G6)

**Goal:** Put the multiplayer that the core already models onto a network. Scope is LAN or a host whose port others can reach directly.

**Prerequisite met:** two or three real people will sit down for a networked match (confirmed by the user on December 12, 2026). Set the date with them when G6 starts.

| Milestone | Scope |
|---|---|
| G6.1 Host and join | **Built** on December 20, 2026: play between computers, as [multiplayer-v1.md](multiplayer-v1.md) describes it. The [outcome](#outcome-of-g61) below lists what it covers and what it left out |
| G6.2 First networked playtest | Two matches on a regional map, from start to finish: two or three humans plus AI seats, and then humans only. The second runs on the dedicated host with no key set, offers battles between humans, and includes everyone disconnecting and rejoining. Then one six-sided global match, with AI commanders in the seats that people don't fill |

**Hypothesis:** The group finishes one networked match with AI seats and one without, and the waits for other humans and for AI consultations feel acceptable.

**Out of scope here:** NAT traversal, relay servers, matchmaking, accounts and asynchronous play by turn file. Each is a candidate after the first release.

### Outcome of G6.1

People on different computers play one match. One hosts from the game, or from `AgentWars.Host dedicated` with no window, and the others join by address.

- **Joining.** The listener accepts other computers when the host says so. Connections are encrypted, a match password is optional, and each player gets a rejoin token for their seat.
- **Before and after a match.** The lobby with its chat, the map, seats, homes and options, Load saved match, and New match with the same people.
- **Match options for several humans.** The turn, beat and offer clocks, what happens when a player drops (including Pause and ask the host, and the optional stand-in commander), Pause on disconnect, battles offered, the beat limit between humans, and what knocked-out players see and send.
- **During a match.** The Players tab, the banners and the drop dialog, and watching another player's battle.

**Left out:**

- NAT traversal, relays, accounts and a vouched certificate.
- Saving and loading from the game menu, which are built since ([ux/save-and-load.md](ux/save-and-load.md)).
- The smaller gaps that [multiplayer-v1.md](multiplayer-v1.md) listed as not built, all built since. The replay of a battle's beats and the host player's Load game… in a match between computers are described in [ux/replay-panel.md](ux/replay-panel.md) and [ux/save-and-load.md](ux/save-and-load.md). Since December 22, 2026, the Match tab of Settings changes the battle options during a match ([ux/settings.md](ux/settings.md)), and the Players tab's Give to AI hands a seat of a loaded match that nobody has taken to an AI commander ([ux/players-tab.md](ux/players-tab.md)).

**Not tried in a window:** a battle between two people that ends because one side is wiped out. The tests cover it, and a battle between two people was played in a window to its 20-beat limit. No trial used two separate computers. That is the playtest of G6.2.

---

## Step 3: Visual Pass (G7)

**Goal:** Raise the map from functional to attractive and readable, and test whether it matters to players. Polish has no natural end, so this phase keeps a limit: **one review round for each of G7.4, G7.1 and G7.2, then the playtester comparison.** Go further only if the user asks.

| Milestone | Scope |
|---|---|
| G7.1 Terrain, lighting and camera | Materials, water, lighting, camera feel, fog styling, and the terrain hints for each terrain class. **Built** on December 15, 2026: the camera glides, hints for every class and blocks on a match's urban cells, ground materials with a rebalanced palette, a shallow band, glint and waves on the sea, softer shadows with ambient occlusion at the close views, and a faint distance haze, with the slow frames of a turn change only partly fixed (see the notes below). National and state borders were built in the short visual pass (G7.4). The user's one review round for G7.1 follows |
| G7.2 Units and feedback | Final coin tokens with raised unit symbols, stacks, selection, routes, combat and destruction markers, the battle view. **Built** on December 15, 2026: coins with a rounded lit rim and a count badge held between 13 and 20 pixels, raised symbols built from the reference's SVG files at the nearer views, a pulsing selection ring, lifted selected stacks, an outline on the player's coin under the pointer, combat and loss marks that pop in and pulse, lost coins that flash, shrink and sink with sparks, the map proof's and battle's sample coins drawn as the match's, flowing march and ferry lines, and arcs for flights, strikes and missiles, with a warm-up of the coins behind the loading screen. The slow frames of a turn change are recorded and left. The user's one review round for G7.2 follows |
| G7.3 Playtester comparison | The same players, the same match, both builds |
| G7.4 Short visual pass | Built before the preview, and required for it: a first version of the light, water and unit tokens (a visible, shaded edge that makes each token a solid piece, and a short stem from the token down to its hex), and place and city names, coastlines, national and state borders, roads and railways on the map. **Built** on December 14, 2026, with its one review round by the user. What differs from the reference, and why, is in [ux/map-surface.md](ux/map-surface.md), and the frame times are in [architecture-v1.md](architecture-v1.md), Measured Frame Times. G7.1 and G7.2 finish the rest after the preview |

G7.4 left the map's color palette as it was. Earlier changes to the palette touched only some colors, such as the darker seas. G7.1 then rebalanced it by the user's decision, with ground materials (see [ux/map-surface.md](ux/map-surface.md), Known Deviations).

On December 22, 2026, after the user called the map noisy, side-by-side pictures of whole palettes were made, and the user chose Fewer, with fewer color families, as the default. The palette the map had before stays as Classic, beside Calm and Standard, in the Map palette setting of what was then the This computer tab ([ux/settings.md](ux/settings.md)). On December 23, 2026 the reference's Topographic, Nautical and Night themes joined them as palettes, and a pick now applies at once.

The terrain hints and the coin tokens are new art inside the same limit. The hints are small low-polygon models, self-made or under a license that allows redistribution ([licensing-and-data-v1.md](licensing-and-data-v1.md)). If time is short, ship fewer kinds of hint rather than rougher tokens: the tokens carry information, and the hints don't.

**Playtest hypothesis:** The same playtesters find the Godot map clearly more readable and engaging than the reference map, and viewers of a recorded match say the same. If it fails, visual work stops at "good enough," and that is a finding worth recording.

---

## Step 3: Packaging and Distribution (G8)

**Goal:** A build that someone who is not you can download, configure and play, alone or with friends.

| Milestone | Scope |
|---|---|
| G8.1 Settings, first run and resilience | First run, a check of key storage on every platform, graceful failures, logs a player can find and send. The client's parts are built (December 16, 2026): a quiet first start, the key checks (tests and the release checklist's checks by hand), failure sentences that point to the log, the one-time notice, the About tab, and a log with times, a header and no home folder. The host's error paths for saving and loading are built: a refused file has its own sentence, a failed write is tried again, and a failed automatic save is logged and changes nothing. A fault in the host ends the match or the lobby step with a sentence that points to the log, and a guest reads that an error on the host ended the match (December 21, 2026). The console and dedicated host keep a log file with times and a header, and log model failures, so a person can send it. |
| G8.2 Reference bug fixes | Built (December 20, 2026): the 16 bugs that the port copied from the reference are fixed, below |
| G8.3 Export and release | **Built** on December 22, 2026: export presets for Windows, Linux and macOS, a scripted headless export of each, the dedicated host program inside each platform's download with instructions for running it (`DEDICATED-HOST.md`), a release package and workflow that build all three downloads, clean-machine checks of the Windows and Linux programs (`tools/clean_machine`, a plain Ubuntu 24.04 container for Linux), the notices bundle, the port's own README and the How to play guide that the game menu's How to play and the top bar's Help open. The host now finds its map packs beside itself. **What is left:** the repository made public and signing (G8.4 and G8.5), a test of the Linux download on a real desktop that draws the map, and a test of the macOS download on a Mac, which has been exported and never started. |
| G8.4 Signed builds | Before the preview: the release package and workflow, built. Certificates and signing for the port and the Electron build wait for the owner's account, below |
| G8.5 Public source and preview | Before the preview: the repository made public, and the preview's downloads, below |

### Milestone G8.2: Reference Bug Fixes

The port copied the reference's behavior, bugs included, because that is how it was checked. This milestone fixed those bugs, after the rest of the port was done and before the first release, so the release and its playtest have the corrected game. The preview comes earlier and still has them.

**What it covered:** the 16 reference bugs that were known by then, in combat, planning, the briefings and the client. The record is in [combat-rules-v4.md](combat-rules-v4.md), Reference Bugs Fixed in the Port. A bug found later is not copied and not fixed on the side: it is reported, listed under Open Reference Bugs there, and put to the user, except for a small, tested fix of an AI side planning with something it can't see. Mistakes in the port are not on the list. They are fixed when they are found.

**How each bug is fixed:**

- **One change for each bug,** with a test of the corrected behavior and an update to the document that describes it.
- **The comparison with the reference stays.** A recorded or exported turn that uses a corrected rule no longer matches. Each one is named with the bug that explains it, and all other turns must still match.
- **The AI is told the truth.** When a fix changes a rule that a briefing, prompt or odds estimate describes, they change with it.
- **The user is asked about balance.** If a fix changes how strong something is, such as air drops that can now land on a defended hex, the user hears about it before the release playtest.

**Done when** every entry on the list is fixed, or the user has chosen to keep it as a rule. Done: all 16 are fixed, each in its own change with a test of the corrected rule, and no bug is open.

### Milestone G8.4: Signed Builds

Players should not have to work around a warning to start the game. Both games are signed by the same publisher, so the trust that one earns helps the other.

**The preview ships unsigned** (decided December 15, 2026). Signing is added after the owner opens the account, and Done when below applies to the first signed build. The preview's download tells players to expect "Unknown publisher" and how to check its SHA-256 sum.

**Built** (December 15, 2026), without signing: `licenses/` holds Godot's and the .NET runtime's notices, which every export carries and two checks keep in step with the versions shipped. `python -m tools.release_package` exports all 24 maps, checks the folder and writes the zip with its SHA-256 sum. `.github/workflows/release.yml` builds that zip, about 618 MiB, on a `v*` tag and keeps it as an artifact, with its actions pinned to full commit ids, and a guardrail keeps secrets out of every workflow that a pull request can start. [release-checklist.md](release-checklist.md) lists the owner's steps, signing included.

| Platform | How it is signed | Cost, checked December 13, 2026 | What a player sees |
|---|---|---|---|
| Windows | Azure Artifact Signing, open to individuals in the United States and Canada. The publisher shown is the owner's legal name | $9.99 a month | The publisher's name instead of "Unknown publisher." SmartScreen can still warn at first (below) |
| Linux | No system-wide signing exists. Publish SHA-256 sums with the downloads | None | No warning. The file may need to be marked as executable |
| macOS | A Developer ID certificate and Apple's notarization. Godot can do both from Windows or Linux with `rcodesign` | $99 a year for the Apple Developer Program | The usual question about an app from the internet, and no block |

- **Signing does not end the SmartScreen warning on its own.** Microsoft says that every new signed file can be warned about until enough people have downloaded it, whatever certificate is used. An expensive EV certificate no longer changes that. The Microsoft Store is the one route without the warning. It costs nothing for an MSIX package, so consider it if the warning puts players off.
- **Sign every program in the download:** the game, its libraries that can be signed, and later the dedicated host.
- **Put a trusted time on every signature,** so that a build stays valid after its certificate expires.
- **Keys stay out of the repository.** Certificates, passwords and account IDs live in the owner's accounts or in GitHub's encrypted secrets, and no pull request check can read them.
- **The Electron build** is signed in its own repository, as a new release made there. Its tag `v3.10.3` stays the reference, and nothing here changes it.

**Done when** a downloaded copy of each signed game shows the right publisher on a clean Windows machine, and, when macOS is included, opens on a Mac without a block.

### Milestone G8.5: Public Source and Preview

**The repository:**

- Check its whole history for keys, personal data and private match recordings. The repository is published with its history as it is, and the commits carry the author's email address (decided December 15, 2026).
- All of `.spec`, the agents' plans and decision logs included, becomes public once the scan finds nothing private in it.
- Keep the code under the MIT license, and list every third-party license and data term as they are. The README says that the terrain data allows non-commercial use only. The preview does not wait for replacement data.
- Write a short README: what works, what is coming soon, known bugs, how to build it, and links to the Electron build's documents. Its notes said that a match could be opened again only with `load=` until the screens for loading existed, which they do since G4.3.

**The downloads,** in order of priority. A later platform never holds up an earlier one:

1. **Windows,** unsigned for the preview (G8.4). The preview needs it.
2. **Linux,** a `.tar.gz` that the release workflow builds and checks in a clean Ubuntu container. It is published once it also passes a test on a real Linux desktop.
3. **macOS,** a universal app in a zip that the workflow builds. It is signed, notarized and published only after a test on a real Mac.

Each holds all 24 maps, whose elevation packs alone are about 457 MiB. Each carries Godot's, .NET's and the data's notices ([licensing-and-data-v1.md](licensing-and-data-v1.md), What a Release Must Carry), stores a typed key safely, and has a log that a player can find.

**Built** (December 15, 2026), apart from what only the owner can do: `python -m tools.history_scan` checks the whole history, commit and annotated tag messages included, for keys, private files and personal data, with the owner's personal patterns in an untracked file, and `tools/history_scan/allowed.tsv` lists the reviewed exceptions, each limited to the commits it names when today's files no longer hold the finding. [release-checklist.md](release-checklist.md) lists the owner's steps.

**Done when** the repository is public, the Windows download is published as a GitHub pre-release, and the checks in The Preview Release have passed.

### Playtest and Endpoint

**Playtest hypothesis:** Three people outside the project download, install and finish a match on at least two platforms, and at least one of those matches is networked.

**G8.3 is the endpoint milestone.** The Godot build then replaces the Electron build as the live game.

**After the endpoint:** a free Steam build, with Steam invites for joining a match. It isn't part of this plan. Scope it once the GitHub release is out.

---

## Stabilization (G9)

Not a phase you start. Fixes ran about 16% of logged time on the Electron build, so expect about 20% on top of any forecast, and spend it inside each phase as defects are found.

---

## Cross-Cutting Concerns

**Five and six sides** are an experiment. Play a six-sided global match at the end of G4 and again in G6.2, then decide whether the maximums stay where they are.

**Playtesting** happens at every phase boundary from G4: a full single-player match at G4, a battle at G5, a networked match at G6, the comparison at G7 and clean installs at G8. Watch without helping.

**Agent-effectiveness metrics** are logged per milestone in [agent-effectiveness.md](agent-effectiveness.md): audit-fix cycles, correction prompts, build-fix loops and runtime-error loops. They no longer decide whether the port continues. A rising count on core slices is a warning to make the slices smaller.

**The Cursor rules file for Godot C#** is a living deliverable. Every Godot 3 API, GDScript idiom or off-main-thread scene access an agent produces becomes a rule.

**Documents stay authoritative.** When the port finds a gap or ambiguity, correct this repository's document first, then the code. Keep a list of corrections: it is the evidence for how well the reference documents served as the port's input.

**Cost and latency.** Every AI consultation logs its trigger, pre-computation time, tokens, tool calls, wall-clock time and cost, as the reference does. Compare against reference figures at the core parity gate and in G4.

**Design discipline carries over.** Features the new architecture makes easy (roads and railroads, a globe view, theatre zoom, alliances, matchmaking) stay tabled until playtesters ask for them.

---

## Open Decisions

| Decision | Decide by | Notes |
|---|---|---|
| What comes first, the full release or a filmed preview | Decided December 13, 2026 | The preview, with the source and a playable build (The Preview Release) |
| How the two games are compared in the video | Decided December 13, 2026 | Both replay the same Electron recording (G4.5). Playing on from an Electron save is not planned |
| How the repository's history is published | Decided December 15, 2026 | As it is, with the authors' addresses in it. No rewrite and no new repository. A committed scan checks it before the repository goes public |
| Which platforms the preview includes | Decided December 15, 2026 | Windows only, unsigned. Linux and macOS wait for a test on a real machine, and macOS is left out of this build |
| Map presentation, 2D or tilted 3D | Decided December 11, 2026 | A tilted 3D camera over exaggerated relief, with light terrain hints, coin tokens that hover over both, and a top-down minimap. Step 2 tested relief, picking, projection and performance |
| Relief exaggeration setting | Decided December 11, 2026 | Three values in Settings, on the This computer tab: Off, Default and High, where High is twice the Default ([ux-specification.md](ux-specification.md)) |
| Default exaggeration for each map scale | Decided December 12, 2026 | 30, 15 and 10 on the strategic map and 3.5, 2 and 1.5 in a battle, accepted by the user after trying the running map ([architecture-v1.md](architecture-v1.md), Map Rendering) |
| Elevation tile levels, format and size budget | Decided December 12, 2026 | Two levels for each map: zooms 5 and 6 for the global map, 5 and 7 for the larger regions, and 6 and 8 for the smaller ones. The user accepted them as sharp enough. All 24 packs are 457 MiB. Zoom 9 for Western Europe would be about 55 MB, and was not built |
| Levels of detail or a terrain plugin | Decided December 12, 2026 | Neither was built. The plain grid mesh met the frame time target on the development machine, and the user accepted the map |
| Map projection | Decided December 12, 2026 | Miller, chosen by the user. Web Mercator was built for the comparison and removed. Equal Earth was not built. The elevation tiles are in Web Mercator tiles and do not depend on the choice |
| How tactical battles work with more than one human | Decided December 11, 2026 | A match option. Human against AI by default, or every battle when all seats are human ([multiplayer-v1.md](multiplayer-v1.md)) |
| What each human seat sees in charts, replay and messages | Decided December 11, 2026, changed December 14, 2026 | Every human gets all the AI sides' relations and messages during the match, and another human's units, production and credits only when it ends ([multiplayer-v1.md](multiplayer-v1.md)) |
| What a human may see in general | Decided December 14, 2026 | What Electron shows its one human. Where several humans make that unclear, the documents record an open question for the user instead of a guess ([multiplayer-v1.md](multiplayer-v1.md)) |
| Save format for a multi-seat host | Decided December 17, 2026 | Built ([save-files.md](save-files.md)). It records which seats are human and which a person held. Every human seat is open again after a load, and no token, password or key is saved. A file of the format version just before is upgraded once when it is loaded (decided December 18, 2026), and any other version is refused |
| Reclaiming or converting seats on load | Decided December 17, 2026 | Built. Any client may claim a human seat. The host may hand one to the AI at the load or while the match waits, and a later load may give it back ([multiplayer-v1.md](multiplayer-v1.md)) |
| Turn timer | Decided December 11, 2026 | Optional per match. It never cuts off an AI consultation ([multiplayer-v1.md](multiplayer-v1.md)) |
| Map packs and Python pipelines | Decided December 12, 2026 | The packs are committed here, and all the pipelines are copied into `tools/`, at the start of G2.2 |
| Whether agents wait at core review points | Decided December 12, 2026 | No. They open a pull request and continue on a branch built on top of it |
| Who may connect to a host and claim a seat | Decided December 12, 2026 | An optional match password, a private rejoin token for each player, and an encrypted connection with a certificate that the host makes for each run (added December 18, 2026, [multiplayer-v1.md](multiplayer-v1.md)). Nobody vouches for the certificate. With a password, the sign-in notices a false host. Without one, nobody can check that they reached the right host, and the join screen says so |
| Who controls a match on a dedicated host | Decided December 12, 2026 | A settings file and environment variables set it up. The first human seat makes the in-match choices ([multiplayer-v1.md](multiplayer-v1.md)) |
| Automatic checks on GitHub | Decided December 12, 2026 | Windows and Linux on every pull request. macOS is checked before release |
| What the host does when every human seat is vacant | Decided December 12, 2026 | The Pause on disconnect match option: any match pauses by default, or only all-human ones. Built in G6.1 ([multiplayer-v1.md](multiplayer-v1.md)) |
| Target platforms and signing | Decided December 13, 2026 | Windows, Linux and macOS, with Windows and macOS signed. The Electron build is signed too (G8.4). The preview is the exception: Windows only, unsigned (December 15, 2026) |
| Whether the release includes the dedicated host | Decided December 12, 2026 | Yes, inside the game download for each platform |
| How AI-only test matches call models | Decided December 12, 2026 | Scripted or recorded replies first. The final matches use an inexpensive real model on a separate key with a spending limit, after the user's go-ahead |
| Release channels | Decided December 11, 2026 | GitHub first, then a free Steam build after G8 |
| What a knocked-out human sees, and whether they can send messages | Decided December 11, 2026 | Two match options while another human is still playing: own view by default, or every side; and messages off by default, or on ([multiplayer-v1.md](multiplayer-v1.md)) |
| Build and Forces console tabs | Decided December 11, 2026 | Added to G4 as G4.4, new work beyond reference parity |
| Most sides in a match | Decided December 12, 2026 | Each map sets its own: six on the global map, three to six on a regional map. Judged by playtests in G4 and G6 ([multiplayer-v1.md](multiplayer-v1.md)) |
| Who plays a dropped player's seat | Decided December 12, 2026 | Standing orders, or an optional stand-in commander set up on the host. Built in G6.1 ([multiplayer-v1.md](multiplayer-v1.md)) |
| How the remaining work is organized | Decided December 12, 2026 | Three steps: the core port, the map alongside it, then the client and release. Replaces the foundation spike, its gate and the hour caps |
| Stabilization reserve size | Decided December 11, 2026 | About 20% on top of any forecast |
| When to fix the bugs copied from the reference | Decided December 13, 2026 | At the end of the port, in G8.2, before the first release. The preview still has them and lists them. Done in G8.2 |
| How the interface relates to the Electron build's | Decided December 13, 2026 | It looks and works the same, adapted for the 3D map and Godot. The user's own decisions come first, then the reference, then the mockups for what the reference lacks ([ux-specification.md](ux-specification.md)) |
| Where a match's options open from | Decided December 13, 2026 | The Settings button opens one dialog with Match for the match's options and This computer for the player's own settings, and later an About tab with the version and the log folder ([ux-specification.md](ux-specification.md), Settings) |
| How the map shows territory | Decided December 13, 2026 | The reference's thick borders, with a dashed inner line for home hexes, and no tint ([ux/map-surface.md](ux/map-surface.md)) |
| G7 fallback if the visual pass is cut short | Decided December 11, 2026, changed December 13, 2026 | All of the short visual pass (G7.4) is required before the preview. Only the later polish (G7.1 and G7.2) may be cut short, and it then stops at a plainer 3D look, not 2D |

---

## Relative Size

These are the version 2.0 estimates. They assumed a person steering agents through each small milestone, so read them only as a guide to which parts are large. They are not a forecast.

| Part | Version 2.0 estimate (hours) | Share of the remaining work |
|---|---|---|
| Step 1: the core (G2.2, G2.3, G3) | 168 to 301 | About 43% |
| Step 2: the map (G2.4) | 18 to 24 | About 4% |
| Step 3: client parity (G4) | 90 to 170 | About 24% |
| Step 3: tactical battle presentation (G5) | 25 to 45 | About 6% |
| Step 3: networked multiplayer (G6) | 25 to 45 | About 6% |
| Step 3: visual pass (G7) | 40 to 80 | About 11% |
| Step 3: packaging and distribution (G8) | 20 to 35 | About 5% |

The shares use the middle of each range and leave out the stabilization allowance.

**Forecast at Core 1.** Record the lines and tests ported, the elapsed time, the user's hours and the model usage for G2.2 and G3.1. Use them to forecast the rest of step 1. Step 3 needs its own measurement, after G4.1, because UI work will not go at the same rate.

### Measured at Core 1

Counted on December 12, 2026 from the repository, with G3.1 still under review and its review fixes not yet committed. Recount G3.1 when it merges. A blank cell is not measured, and nothing in this table is an estimate.

| Measure | G2.2 | G3.1 |
|---|---|---|
| C# lines added, without tests | 2,016 | 6,355 |
| The same, without comments and blank lines | 731 | 2,321 |
| C# test lines added | 2,879 | 4,383 |
| Test methods added | 76 | 157 |
| Pipeline lines copied from the reference (Python, with tests) | 28,555 | None |
| First to last commit | 1 hour 4 minutes (13 commits) | 41 minutes (11 commits) |
| Reference lines ported | | |
| The user's hours | | |
| Model usage | | |

- **The commit times leave work out.** They do not cover planning before the first commit, or, for G3.1, the reviews after the last one. They are not the elapsed time of a milestone.
- **Test methods** are the methods marked `[Fact]` or `[Theory]`. Many are new and not ports. Outcome of G3.1 lists the reference tests that were ported.
- **No forecast follows yet.** It needs the user's hours and the model usage, which the repository does not record. The build-fix and audit counts are in [agent-effectiveness.md](agent-effectiveness.md).

### What Can Move, and What Comes Next

**What can move if time runs short:** G5 can follow G8, because the battle rules still run in the core. G7.1 and G7.2 can end early at the hypothesis test, or stop at a plainer 3D look. The short visual pass (G7.4) can't: the preview needs all of it. G6 can ship after G8 as an update. G8 cannot be dropped: a distributable build is the endpoint.

**What comes next** is the rest of the client's column in Order of Work, after G4.2, G7.4 and G4.6: G8.4 and G8.5. The core's column is done: G3.8 is built and the core parity gate passed on December 19, 2026. After it come the checks to run again once the network play work (G6.1) has merged ([parity-gate.md](parity-gate.md), What to Run Again). **The next checkpoint that matters** is the preview. If it runs late, the Linux and macOS downloads are the first things to drop. The short visual pass (G7.4) stays.
