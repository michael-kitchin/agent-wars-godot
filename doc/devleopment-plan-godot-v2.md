# Strategic Development Plan: Agent Wars Godot Port

*Version 2.0, December 2026. Supersedes the Godot port plan v1.1 (September 2026). The filename keeps the project's historical spelling.*

---

## Status and Context

The Electron build is at **3.10.3** and is feature complete for what it set out to do, with one exception: it has no multiplayer. Since the v1.1 plan was written at milestone 2.4, that build has added regional maps, two to four sides with one commander each, save and load, missiles, fortifications, credits and mercenaries, weather, origin and tech bonuses, commander messages, agreements and propaganda, engine-run operations and postures, match recording, replay, charts, a self-hosted hillshade basemap, and a docked-console UI.

Two decisions were made on December 10, 2026:

1. **Port to Godot with C#.** Not TypeScript through a community binding, and not GDScript.
2. **Design multiplayer in from the ground level.** Every seat, human or AI, is a peer of one authoritative host from the first line of C#. The Electron build gets no multiplayer work.

This plan replaces v1.1 because the reference game is roughly three times the size v1.1 planned for, and because multiplayer changes who owns the game state.

### What Changed Since v1.1

| Topic | v1.1 (September 2026) | v2.0 (this plan) |
|---|---|---|
| Reference build | Milestone 2.4, about one global scenario | 3.10.3 at tag `v3.10.3`, global plus 23 regional maps, two to four sides |
| Reference size | Not measured | About 138k lines in `src/main`, 59k in `src/renderer`, 57k in `src/shared` (TypeScript, tests excluded), plus about 730 test files |
| Specs | Game vision v2, combat rules v3, MCP tools spec v6 | The maintained `doc/` suite of the reference repository, which is current with the code |
| Multiplayer | Out of scope | Designed in from G2; LAN or direct-connect play in G6 |
| Save and load | New work in the port | Exists in Electron; the port redesigns it for a host with many seats |
| Replay and recording | Basic turn replay was new work | Recorder, replay and charts exist in Electron; the port reaches parity |
| UI design | Done inside the presentation milestones | Its own phase (G1), before the spike, on paper |
| pocketken.H3 | Believed unmaintained since about 2022 | Version 4.5.0.1 (July 2026), ports H3 C 4.5.0, Apache-2.0 |

### What Carries Forward

- **The rules, the AI design and the prompts.** The port reproduces the reference game's behavior. Rule changes wait until the core passes its parity gate.
- **The documentation suite.** The reference `doc/` folder is the primary input, and this repository grows its own copy of it ([README.md](README.md)).
- **The generated data.** Terrain, region, weather, naming and basemap packs are reused as data. The Python pipelines that build them move or are referenced, not rewritten. The basemap pipeline gains one step, which writes elevation tiles for the 3D relief (G2.4, G3.1).
- **The process.** Cursor, the four-prompt cycle, the coding rules, audits, and `.spec` execution plans.

### What Does Not Carry Forward

- **Code.** No TypeScript is run or embedded by the Godot build. The reference code is read to settle ambiguity and is the authority when a document disagrees with it, until the port passes parity (see [README.md](README.md), Which Side Wins a Disagreement).
- **Electron, Leaflet, uPlot, better-sqlite3 and the npm-based guardrails.** Each gets a C# or Godot replacement ([licensing-and-data-v1.md](licensing-and-data-v1.md)).
- **The one-human assumption.** In the reference code, `HUMAN_SEAT_ID` is used in 103 source files. The port has no equivalent constant ([multiplayer-v1.md](multiplayer-v1.md)).

---

## Planning Assumptions

**Capacity.** 9 to 10 hours per week, with a downside case of 6.9 hours per week (the March to September 2026 average). Dips may recur without warning. Re-check these against Toggl at each gate, because they predate the October to December work.

**Hour budgets, not calendar weeks.** Each milestone carries an hour estimate. If a milestone reaches 1.5 times its upper estimate, cut scope within it. Where a phase has a hard cap (G2 and G7), the cap wins. Every milestone produces something runnable or reviewable, and states a hypothesis.

**Estimates after G2 are low confidence.** Toggl data stops in September 2026. Velocity since then looks much higher (multiple opponents took under 12 hours, the regional game about 8), but it has not been measured. The G2 gate replaces every later estimate with measured velocity.

**Pacing with uneven capacity.** Every phase ends in a runnable or reviewable state, so each phase boundary is a safe place to pause. When time gets scarce, finish the current milestone rather than starting the next.

**Stabilization is budgeted.** Fixes ran about 16% of logged time on the Electron build. This plan reserves about 20% on top of milestone estimates.

**Agentic workflow.** Cursor with the four-prompt cycle: generate an execution plan in `.spec`, audit the plan, implement the phases, audit the implementation. No hand-authored production code. Godot MCP servers are part of the toolchain from G0.2.

**Prompts are frozen during the core port.** The briefing format, system prompts and response contract do not change until the G3 gate passes, so AI behavior stays comparable across builds.

**The Electron build stays live.** It remains the build for YouTube matches and talks until the port beats it. It takes fixes only, so it stops being a moving target.

**No commercial release.** The endpoint is a packaged, distributable, free build on GitHub. A free Steam build follows it. The EarthEnv non-commercial term still applies to the terrain data ([licensing-and-data-v1.md](licensing-and-data-v1.md)).

---

## Target Architecture Summary

The full design is in [architecture-v1.md](architecture-v1.md), and the multiplayer model is in [multiplayer-v1.md](multiplayer-v1.md). The short version:

- **`AgentWars.Core`** is a C# class library with no Godot reference. It holds the rules, the turn lifecycle, pre-computation, the briefing generator, the AI tool services, the OpenRouter client and persistence.
- **One host owns the game.** The host holds the only authoritative state, runs resolution and every AI consultation, and sends each seat only its own view.
- **Every seat is a peer.** A seat is human or AI. A single-player game is a host with one human seat, running in the same process as its client.
- **Clients talk to the host through one protocol.** In-process calls for single-player, a socket for networked play. The Godot client never reads the database or the authoritative state.
- **The Godot project is presentation and input only.**

---

## Phase G0: Close-Out and Learning (Milestones G0.1 to G0.2)

**Goal:** Freeze the reference, harvest the data only it can produce, and learn the Godot .NET toolchain on a throwaway project.

**What you'll have at the end of Phase G0:** A frozen, tagged reference build with recorded reference matches and golden data; a working Godot 4.7 .NET toolchain with Cursor rules and MCP servers; and a first set of agent-effectiveness numbers.

### Milestone G0.1: Reference Freeze and Golden Data (10 to 18 hours)

**Build:**

1. **Pin the reference.** The reference is tag `v3.10.3`, which has the same rules and prompts as 3.10.2 and adds full-detail recording. The leftover 3.10.2 execution plan has already been moved out of `.spec/`. From here on, fix Electron bugs only when they would corrupt reference data or embarrass a public match.
2. **Extend the match recorder where parity needs it.** The recorder already writes frames per strategic turn and tactical beat, the committed orders of every owner, consultation summaries, and combat dice for playback (reference `doc/match-recording.md`). Add what the port's verification needs and the recorder lacks: every random draw in order (not only combat dice), each seat's view at the turn start, and every consultation's full briefing text and reply.
3. **Export golden data.** From h3-js: `latLngToCell` for a few hundred sample points, and boundaries, children, rings, local IJ and grid paths for the cells of the global map and two regional maps. The reference's production code imports 18 h3-js functions, including three directed-edge functions used for range perimeters; cover each one.
4. **Record reference matches.** At least one global and two regional matches with three or more sides, covering sealift and airlift, missiles, air strikes on each infrastructure type, fortifications, mercenaries, agreements and messages, and at least one tactical battle of each kind (human and AI-only).

**Hypothesis:** Each recorded turn holds everything the documents say a turn's outcome depends on. Check it against the reference combat rules and AI documents input by input before freezing.

**Learning focus:** What counts as observable behavior. The recording format is the contract the port must meet.

**Outcome so far (December 11, 2026):** Not complete.

- **Reference build.** 3.10.3 adds the opt-in full-detail recording (`AGENT_WARS_RECORD_FULL_DETAIL`), the `recording:coverage` check and the `golden:h3` export, and the reference is pinned to it.
- **Golden data.** The h3-js golden files are in `reference/h3/`, described in [reference/README.md](../reference/README.md).
- **Input audit.** It is the section What a Turn's Outcome Depends On in the reference's `doc/match-recording.md`. It found no unrecorded input that changes a result.
- **Still to do.** Play the three reference matches by following the reference's `doc/reference-matches.md`, check them with `recording:coverage`, and put them in `reference/recordings/`.

### Milestone G0.2: Godot .NET Learning Project (10 to 15 hours)

**Build:** A throwaway toy, not the real port. A flat plane with a few dozen hand-made hexes, a camera with pan and zoom, click selection, one unit token that moves hex to hex, and a side panel showing the selection. Add one background task that reports back through `CallDeferred` while the UI stays responsive. Then run two copies of the toy and pass a "ready" message between them over a socket.

**Set up the toolchain:**

- **Godot 4.7.2 .NET** (the project stays on 4.7.2) and the .NET SDK it requires. Verify the SDK version at setup.
- **A Cursor rules file for Godot 4.7 C#.** `partial` classes deriving from Godot types, `[Export]` and `[Signal]`, 4.x node and method names, and a list of Godot 3 and GDScript idioms to reject. Grow it every time an agent makes a version mistake.
- **Godot MCP servers.** One that runs the project and returns its output and errors, and one that reads and edits scenes. Confirm both work from Cursor.

**Outcome so far (December 11, 2026):** The toolchain and the toy are built.

- **Toolchain.** Godot 4.7.2 .NET is installed outside the repository and found through `GODOT_PATH`. Two pinned MCP servers are configured for Cursor and Claude Code. Setup steps and commands are in [AGENTS.md](../AGENTS.md).
- **Toy.** `learning/HexToy/` has a 37-hex board under a pan and zoom camera, selection with one token, a cancellable background survey beside a frame readout, and a loopback ready exchange between two copies. The engine-free logic and its tests are separate from the Godot project.

Godot 4.8 came out on December 10, 2026, and the project stays on 4.7.2. The toy targets `net8.0` and builds with SDK 10.0.102, and the engine runs it on .NET 10.0.2. A headless load check reads Godot's output, because Godot exits with code 0 even when a script fails.

The first numbers are in [agent-effectiveness.md](agent-effectiveness.md). The windowed run and the two-copy run both passed on December 11, 2026. In the windowed run, the longest frame during a survey was about 25 ms. The two-copy run first exposed a crash on exit, when a worker thread called `CallDeferred` while Godot was shutting down. The toy is fixed, and the trap is in the Godot rules file.

The check from inside Cursor, the hours and the hypothesis verdicts wait for the user.

**Hypothesis:** By the end you can predict where a Godot concept lives: scene or script, node or resource, signal or direct call. Runtime-error loops per task fall between the first and last tasks.

**Anti-pattern warning:** This project is disposable. Do not extract "reusable" pieces from it. Its value is the rules file, the MCP setup, and what you learned about how agents fail in Godot.

---

## Phase G1: UI Design (Milestones G1.1 to G1.2)

**Goal:** Decide what the Godot client shows and how it behaves, on paper, before any client code exists. Dense data UI is Godot's weakest area and the reference's 59k-line renderer is the largest single port risk, so design it while it is still cheap to change.

**What you'll have at the end of Phase G1:** A UX specification for the Godot client ([ux-specification.md](ux-specification.md)), low-fidelity mockups of the main screens, and a decision on the map's presentation (2D or tilted 3D). The element documents in `doc/ux/` come later, with the screens they describe.

**Why on paper first:** Everything here can be thrown away for the cost of the hours spent. It also tells the spike which UI risks to test.

### Milestone G1.1: Screen Inventory and Interaction Model (8 to 12 hours)

**Build:**

- **Inventory the reference UX suite.** The reference `doc/ux/` holds 33 element documents (4,232 lines) with a fixed heading set. They describe behavior mixed with DOM details: Leaflet panes, CSS, z-indexes and file paths. For each document, record in one inventory row what changes in Godot terms and for several humans. The full translations are written in G4 and G5. Start this repository's `doc/ux-specification.md` routing table from the same element list.
- **Add the multiplayer surfaces.** Host or join, seat assignment, waiting on other players, a player dropping and rejoining, human-to-human messages, and what each seat sees in charts and replay ([multiplayer-v1.md](multiplayer-v1.md)).
- **Define the interaction model.** One explicit interaction mode at a time, no stacked modals, and Escape always returns to the base map mode (the 2.45 lesson). List every mode and every transition.

**Outcome so far (December 11, 2026):** [ux-specification.md](ux-specification.md) has an inventory row or a named place for all 33 reference documents, the interaction modes, Escape's order, and the surfaces for several humans. It has no open questions.

**Moved on December 11, 2026:** translating the 33 element documents and writing `ui-style-guide.md` moved from here to G4 and G5. Nothing in G2 needs them, the reference documents apply until they are replaced, and the G2 map spike could still change what they say. The hour estimates for G1, G4 and G5 have not changed yet. The re-estimate after the G2 gate must count this work in G4 and G5.

**Hypothesis:** Every function a player uses in the reference build has a place in the inventory, and every new multiplayer surface has a screen.

### Milestone G1.2: Mockups and Map Presentation Decision (7 to 13 hours)

**Build:** Low-fidelity mockups of the main screen, the new-game and lobby flow, the console tabs, the chat panel, the charts dialog, replay, a tactical battle, and the end-of-match screen. Decide the map presentation: a flat 2D map like the reference, or the tilted, relief-shaded 3D map in the spirit of a Total War campaign map that v1.1 proposed. Record the choice and why. The G2 map spike then tests that choice.

**Outcome so far (December 11, 2026):** Thirteen boards are drawn, on the [design canvas](https://claude.ai/artifact/UoLC2EPnS21bir6iv816DB) with PNG copies in [.spec/mockups](../.spec/mockups/), and the presentation is decided: a tilted 3D map with exaggerated relief, terrain hints and hovering coin tokens ([ux-specification.md](ux-specification.md)). The hypothesis below hasn't been tested with a playtester yet. That test is the last work in G1, and its script is in [.spec](../.spec/2026-12-11-mockup-playtest-script.md).

**Hypothesis:** A playtester shown the mockups can say how they would do a full turn without explanation.

**Anti-pattern warning:** Mockups, not a design system. Color, type and chrome carry over from the reference `doc/ui-style-guide.md` until G8.

---

## Phase G2: Foundation Spike (Milestones G2.1 to G2.4)

**Goal:** Prove the riskiest parts of the port in real project structure before committing to it: the host and seat model, the porting rate on real tested code, the non-blocking LLM and database path, and the map. This is a decision gate with a **hard cap of 50 hours**.

**What you'll have at the end of Phase G2:** The final solution layout; a host that runs two seats through a ready-commit-resolve loop with per-seat views; a ported, tested slice of `src/shared`; a streaming LLM call and a database save that never stall the UI; the map rendered with accurate selection; and measured answers to the gate criteria.

**Critical decision before starting Phase G2:** Resist porting game rules here. Each milestone ports only what it needs to answer its question.

### Milestone G2.1: Solution Skeleton, Seats and the Host Loop (10 to 14 hours)

**Build:** The solution layout from [architecture-v1.md](architecture-v1.md). In `AgentWars.Core`, the seat list, a stub game state, turn resolution, per-seat view projection, the order envelope and the commanders. In `AgentWars.Host`, the host session, the protocol and both transports: in-process, then a socket between two processes on one machine. A console runner, which is `AgentWars.Host` itself, that plays two to four stub seats through ten turns of ready, commit and resolve.

**Hypothesis:** Adding a third seat, human or AI, needs no change outside the seat list. A client never receives state its seat may not see.

**Anti-pattern warning:** No actor framework, message bus or dependency-injection container. A host class, a seat list, a transport interface with two implementations, and plain records.

**Outcome so far (December 11, 2026):** The skeleton is built, and every automated test passes, including the two-process tests. The hours and the verdicts on the two claims wait for the user.

- **Solution.** `AgentWars.slnx` has `AgentWars.Core`, `AgentWars.Host`, `AgentWars.Presentation`, their two test projects and `AgentWars.Godot`, all on `net10.0`, with analyzers and warnings as errors. `AgentWars.Presentation` and `AgentWars.Godot` are shells. `tools/check_scene.py` loads the client headless and fails on a thrown script, which was checked once on purpose. It passed again in the final review, and so did HexToy's own build, tests and load check, so the port's root files do not affect the toy.
- **Seats and the stub game.** The stub game ports no reference rules. Core tests cover seat counts, the generator against values from the reference's algorithm in Node, order checks, turn resolution, views and the commander deadline.
- **First claim.** One host loop plays every seat list in the host tests: human with AI, AI with AI, three humans, human with two AIs, and two humans with two AIs. Only the seat list differs. Three humans and two humans with two AIs also play over sockets.
- **Second claim.** A hidden-state test encodes every message that three clients receive and finds no other seat's unit IDs, over both transports.
- **Waiting rules.** The first turn waits until every human seat has been claimed once. A dropped client's seat goes vacant and can be reclaimed, and orders it had committed still count. Ready can be taken back. A commander that never finishes or gives illegal orders, a client that stops reading, a connection that fails and a client that sends a bad line each fail alone. A flood of requests from one client does not cut off another that reads slowly.
- **Console program.** `AgentWars.Host` has local, host and join modes. All three are tested through `MatchRunner`, with host and join playing one match over a socket in one process. Another test starts the host and its joiners as separate processes and passes for two humans, two humans with an AI, and three humans. The three modes were also run by hand, with the host started first and with the joiner started first. Every process finished ten turns and exited with code 0.
- **Not built.** The turn timer, the pause-and-ask option, handing a seat to an AI, play between machines, sign-in, the naming check and the check that keeps Godot out of the core.

Counts for the gate are in [agent-effectiveness.md](agent-effectiveness.md), with the hours left blank for the user.

### Milestone G2.2: Shared-Slice Port (8 to 11 hours)

**Build:** Port a slice of the reference `src/shared` that the renderer depends on, with its tests: H3 resolutions and hex geometry, map extent and terrain cover rules. Add pocketken.H3 and run the G0.1 golden tests against it. Add minimal C# guardrails: analyzers, warnings as errors, a naming check and a project reference check that keeps Godot out of the core.

**Hypothesis:** Ported tests pass unchanged in meaning. pocketken.H3 matches h3-js on every golden case, or each mismatch has a verified workaround.

**Measure:** Lines ported per hour, tests ported per hour, and audit-fix cycles per task. These numbers re-estimate G3 and G4 at the gate.

**Trimmed on December 11, 2026,** from 12 to 16 hours, to make room for relief in G2.4. Range perimeters and the panel text helpers move to G4, with the rest of the presentation logic. The slice is smaller, so treat its porting rate as a rougher number.

### Milestone G2.3: Non-Blocking LLM and Database Path (6 to 7 hours)

**Build:** The OpenRouter client with `HttpClient`: request construction, the per-seat key, cancellation, streaming and errors. The SQLite worker with one writer. Port one briefing section that needs no rules, the ASCII hex map, and compare it with recorded reference briefings. The unit roster and the strategic overview counts wait for G3.5, which ports the whole briefing. (Trimmed from 8 to 10 hours on December 11, 2026, for the same reason as G2.2.) A stress harness: an LLM consultation and a full save run while the camera pans.

**Hypothesis:** No frame exceeds 100 ms during a consultation plus a save. The ported briefing section matches the reference text after whitespace normalization.

### Milestone G2.4: Map Spike (18 to 24 hours)

**Build:** One regional map and the global map in the tilted 3D presentation chosen in G1.2, from the existing generated packs plus elevation. The design is in [architecture-v1.md](architecture-v1.md), Map Rendering.

- **Elevation.** A script that writes elevation tiles for these two maps from GMTED2010, at a strategic level and a battle level. Measure the size of both.
- **Relief.** Grid meshes raised by a vertex shader, with the exaggeration as a live setting. Find the Default for each map scale, then check Off (true heights) and High (twice the Default).
- **Cells.** Hex borders, territory tint and fog from a per-cell state texture or equivalent, drawn on the raised surface.
- **Picking.** Click selection against the raised surface, from the CPU copy of the heights.
- **Tokens.** One token and one stack that hover over the relief, on flat and on steep hexes.
- **One battle.** Cut a battle heightmap from the battle tiles for one steep hex, and draw it.
- **Projection.** Compare Web Mercator with one compromise projection and record the choice. Hold the final tile format until this is settled.

Terrain hints are represented by one instanced placeholder (trees), to measure their cost. No hint art, no token art.

**Hypothesis:** The map reads at a glance at every zoom level, and relief doesn't hide tokens, borders or tint at any camera rotation, on Default or High. It holds 60 frames per second on the development machine with every hex on screen. Selection agrees 100% with the golden `latLngToCell` values for points more than one texel from a cell boundary. The 180° meridian draws correctly (the reference still has two Known Deviations there).

**If relief fails:** lower the exaggeration and the mesh detail first. If it still hides information or misses the frame rate, keep the tilted camera over a flat map, which is the plainer 3D look the plan already accepts.

**Anti-pattern warning:** This is a map for one game, not a terrain engine. Try the simplest mesh before adding levels of detail or a terrain plugin.

### Decision Gate After G2

All six criteria must pass to continue:

1. No frame over 100 ms during a consultation plus a save.
2. Selection and overlay agree 100% with the golden cell IDs on the sample set, picked on the raised surface.
3. pocketken.H3 matches h3-js on the golden set, or every mismatch has a verified workaround.
4. The host loop runs with three seats over the socket transport, and no client receives another seat's hidden state.
5. G2 finishes within its 50-hour cap.
6. Audit-fix cycles per task fall from G0.2 to the second half of G2.

**If any criterion fails:** stop and record why. The Electron build stays the live game. The spike, its numbers and its write-up are a legitimate "we measured and chose" outcome.

**If the gate passes:** re-estimate G3 to G9 from the G2.2 porting rate before starting G3.

---

## Phase G3: Core Port to Parity (Milestones G3.1 to G3.8)

**Goal:** Rebuild the complete game logic in `AgentWars.Core`, host-authoritative and multi-seat from the start, verified against the reference recordings. By the end the core plays full matches headless.

**What you'll have at the end of Phase G3:** A headless C# engine that plays every map and rule option of 3.10.3 with any mix of human and AI seats, a verification suite that passes against the reference recordings, save and load, and a console runner that plays AI-only matches end to end.

**Source of truth:** The reference `doc/` suite first, then the reference code to settle ambiguity. Every ambiguity found becomes a correction in this repository's documents.

**Why the core before any real UI:** Agents iterate in a `dotnet test` loop in seconds. Presentation built on a verified core is built once.

### Milestones

| Milestone | Scope | Hours (low confidence) |
|---|---|---|
| G3.1 State, seats, turn lifecycle, maps and scenarios | Game state, the seat collection, the turn state machine, the RNG interface (seeded and replay), map pack loading for the global and all regional maps, region-versus-region seeding, win rules and knockout. Also the elevation tile step in the basemap pipeline, run for every map (4 to 8 of these hours) | 19 to 38 |
| G3.2 Movement, fog and production | Standing orders, routes, terrain, fog per seat, control, production, caps, credits, fortifications, mercenaries | 20 to 40 |
| G3.3 Combat and air power | The full resolution order from embark to melee, missiles, air strikes and drops, ranged fire, head-on contact, sieges, bonuses, weather, infrastructure | 25 to 45 |
| G3.4 Sealift and airlift | Cargo, embark and disembark, transport loss, campaign lifts | 10 to 20 |
| G3.5 The hybrid AI | Pre-computation, the briefing generator, callbacks and overrides, the tool services, the response envelope, memory, operations, postures, campaigns, the commander pool and its deadlines | 35 to 60 |
| G3.6 Commander messages and agreements | Messages between any seats, the humans' Public channel, the talk round, stances, agreements and their limits, propaganda | 15 to 25 |
| G3.7 Tactical battle rules | Multiplication, entry-side injection, beats, ranged and melee, exit mapping, AI-only battles, battle prompts; the multi-human battle rule chosen in [multiplayer-v1.md](multiplayer-v1.md) | 15 to 30 |
| G3.8 Save, load, recording and statistics | The host's save format, rejoin from a save, the recorder, per-turn statistics | 15 to 25 |

**Verification:** Replay each recorded reference turn with its recorded draws and compare movement, control, production, casualties, infrastructure and briefing text exactly. The briefing comparison is the single most important check: AI behavior depends on it, and drift there is invisible in play.

**Learning focus:** Where C# formatting and culture settings silently change briefing text (number formats, table padding, line endings).

### Decision Gate After G3

Proceed when:

1. The verification suite passes for every reference turn, or each remaining mismatch is a documented correction.
2. The console runner completes AI-only matches on the global map and at least five regional maps with two to four sides.
3. A match saved at any point, including mid-battle, reloads and finishes with the same final state as an uninterrupted run, with AI replies replayed from the consultation log.
4. Cumulative hours are within 1.3 times the re-estimate made at the G2 gate.

If only criterion 4 fails, the port is sound but slow: re-plan G4 to G9, most likely by deferring G7 and capping G8, rather than abandoning. Prompt tuning may resume after this gate.

---

## Phase G4: Client Parity (Milestones G4.1 to G4.4)

**Goal:** Make the verified core playable in Godot at parity with the reference UI, to the G1 design.

**What you'll have at the end of Phase G4:** The complete strategic game playable single-player in Godot, with the console, chat panel, charts, replay, save and load, and the end-of-match screen. Then the Build and Forces tabs, which the reference only has as placeholders.

**Critical prerequisite:** The client needs a large part of the reference `src/shared` as presentation logic: the renderer imports about 207 shared modules directly, about 39k lines. Much of it is also used by the engine and arrives in G3. Port the rest as plain C# in `AgentWars.Core` or a presentation library with no Godot reference, so it stays testable.

**UX documents:** Write each element document in `doc/ux/` just before its screen is built, following [ux-specification.md](ux-specification.md).

- **At the start of G4.1:** `ui-style-guide.md` and the five cross-cutting documents (modes, selection, input, order lifecycle and notifications), because every screen depends on them.
- **In each G4 milestone:** the documents for the elements in its scope.
- **In G5:** the three tactical battle documents (entry markers, battles list and battle controls).

| Milestone | Scope | Hours (low confidence) |
|---|---|---|
| G4.1 Map, units, orders and turn flow | The map scene driven by seat views, the relief from G2.4 for every map, the Relief exaggeration setting, plain coin tokens and stacks that hover over it, every order mode, Ready, resolution playback, the minimap | 30 to 55 |
| G4.2 Console, panels and dialogs | Top bar, console tabs, selection panel, build popups, stack callout, new-game dialog, tooltips, notifications | 30 to 60 |
| G4.3 Chat, charts, replay and results | The chat panel, the charts dialog and relationship graph, replay, the end-of-match screen, save and load screens | 20 to 35 |
| G4.4 Build and Forces tabs | New work, not reference parity, started after G4.1 to G4.3: the side-wide Build tab and the Forces order of battle ([ux-specification.md](ux-specification.md)) | 10 to 20 |

**Hypothesis:** A playtester who knew the reference build finds every function they used, and nobody reports modal lock-in.

**Learning focus:** Godot `Container` layout, `Theme` resources and keeping UI code thin over seat views. Compare agent effectiveness on UI with the core port; this is where Godot versus web will show.

---

## Phase G5: Tactical Battle Presentation (Milestones G5.1 to G5.2)

**Goal:** Present the tactical layer, whose rules already run in the core from G3.7.

| Milestone | Scope | Hours (low confidence) |
|---|---|---|
| G5.1 Zoom transition and battle rendering | The battle in the same tilted 3D camera, over a battle heightmap cut from the battle tiles, battle footprint, sub-units, entry sides, the force bar, beat playback | 15 to 25 |
| G5.2 Battle interaction and AI play | Beat orders, ranged targeting, exit, AI-only battles to watch, battle statistics | 10 to 20 |

**Hypothesis:** A tactical battle feels different from strategic resolution while keeping the plan-commit-resolve rhythm.

If playtesters never used tactical battles in the reference build, consider deferring this phase to after G9. The rules still run in the core.

---

## Phase G6: Networked Multiplayer (Milestones G6.1 to G6.2)

**Goal:** Put the multiplayer that the core already models onto a network. Scope is LAN or a host whose port others can reach directly.

**Critical prerequisite:** Confirm that two or three real people will sit down for a networked match. This was the playtesting rule for multiplayer from the start and it has not been checked yet. Ask before G6, not after.

| Milestone | Scope | Hours (low confidence) |
|---|---|---|
| G6.1 Host and join | Host a match, join by address, claim a seat, the waiting states, disconnect and rejoin, a dedicated headless host | 15 to 25 |
| G6.2 First networked playtest | Two or three humans plus AI seats in one match, on one regional map, start to finish | 10 to 20 |

**Hypothesis:** Three people finish a networked match with AI seats, and the waits for other humans and for AI consultations feel acceptable.

**Out of scope here:** NAT traversal, relay servers, matchmaking, accounts and asynchronous play by turn file. Each is a candidate after G9.

---

## Phase G7: Visual Pass (Milestones G7.1 to G7.3)

**Goal:** Raise the map from functional to attractive and readable, and test whether it matters to players. **Hard cap: 80 hours.** When the cap is reached, stop.

| Milestone | Scope | Hours |
|---|---|---|
| G7.1 Terrain, lighting and camera | Materials, water, lighting, camera feel, borders, fog styling, and the terrain hints for each terrain class | 15 to 30 |
| G7.2 Units and feedback | Final coin tokens with raised unit symbols, stacks, selection, routes, combat and destruction markers, the battle view | 15 to 30 |
| G7.3 Playtester comparison | The same players, the same match, both builds | 10 to 20 |

The terrain hints and the coin tokens are new art inside the same cap, not extra hours. The hints are small low-polygon models, self-made or under a license that allows redistribution ([licensing-and-data-v1.md](licensing-and-data-v1.md)). If the cap is close, ship fewer kinds of hint rather than rougher tokens: the tokens carry information, and the hints don't.

**Playtest hypothesis:** The same playtesters find the Godot map clearly more readable and engaging than the reference map, and viewers of a recorded match say the same. If it fails, visual work stops at "good enough," and that is a finding worth recording.

---

## Phase G8: Packaging and Distribution (Milestones G8.1 to G8.2)

**Goal:** A build that someone who is not you can download, configure and play, alone or with friends.

| Milestone | Scope | Hours |
|---|---|---|
| G8.1 Settings, first run and resilience | Per-seat keys stored safely, first run, graceful failures, logs a player can find and send | 10 to 15 |
| G8.2 Export and release | Export presets for Windows, macOS and Linux, a scripted headless export, clean-machine tests, the notices bundle, the first release | 10 to 20 |

**Playtest hypothesis:** Three people outside the project download, install and finish a match on at least two platforms, and at least one of those matches is networked.

**This is the endpoint milestone.** The Godot build then replaces the Electron build as the live game.

**After the endpoint:** a free Steam build, with Steam invites for joining a match. It isn't in the estimates or the timeline below. Scope and estimate it once the GitHub release is out.

---

## Phase G9: Stabilization Reserve

A true 20% of the G0 to G8 total, drawn down as needed inside each phase. Not a phase you start; a budget you spend.

---

## Cross-Cutting Concerns

**Playtesting** happens at every phase boundary from G4: a full single-player match at G4, a battle at G5, a networked match at G6, the comparison at G7 and clean installs at G8. Watch without helping.

**Agent-effectiveness metrics** are logged per milestone: hours against estimate, audit-fix cycles, correction prompts, and runtime-error loops through the Godot MCP server. Review the trend at each gate. A rising count on core milestones is a warning; a higher count on UI milestones is expected.

**The Cursor rules file for Godot C#** is a living deliverable. Every Godot 3 API, GDScript idiom or off-main-thread scene access an agent produces becomes a rule.

**Documents stay authoritative.** When the port finds a gap or ambiguity, correct this repository's document first, then the code. Keep a list of corrections: it is the evidence for how well the reference documents served as the port's input.

**Cost and latency.** Every AI consultation logs its trigger, pre-computation time, tokens, tool calls, wall-clock time and cost, as the reference does. Compare against reference figures at G3 and G4.

**Design discipline carries over.** Features the new architecture makes easy (roads and railroads, a globe view, theatre zoom, alliances, matchmaking) stay tabled until playtesters ask for them.

---

## Open Decisions

| Decision | Decide by | Notes |
|---|---|---|
| Map presentation, 2D or tilted 3D | Decided December 11, 2026 | A tilted 3D camera over exaggerated relief, with light terrain hints, coin tokens that hover over both, and a top-down minimap. G2.4 tests relief, picking, projection and performance |
| Relief exaggeration setting | Decided December 11, 2026 | Three values in Settings: Off, Default and High, where High is twice the Default ([ux-specification.md](ux-specification.md)) |
| Default exaggeration for each map scale | End of G2.4 | Starting values are in [architecture-v1.md](architecture-v1.md), Map Rendering |
| Elevation tile levels, format and size budget | End of G2.4 | Two levels for each map. Western Europe measured 15 MB or 55 MB at the battle level, depending on detail |
| Levels of detail or a terrain plugin | End of G2.4 | Only if a plain grid mesh misses the frame rate |
| Map projection (if 3D) | End of G2.4 | Web Mercator for continuity, or Miller or Equal Earth. Elevation tiles follow the choice |
| How tactical battles work with more than one human | Decided December 11, 2026 | A match option, human against AI by default ([multiplayer-v1.md](multiplayer-v1.md)) |
| What each human seat sees in charts, replay and messages | Decided December 11, 2026 | Only what that seat could know until the match ends, then everything ([multiplayer-v1.md](multiplayer-v1.md)) |
| Save format for a multi-seat host | Start of G3.8 | Includes which seat each client may reclaim |
| Turn timer | Decided December 11, 2026 | Optional per match. It never cuts off an AI consultation ([multiplayer-v1.md](multiplayer-v1.md)) |
| Repository move of the Python pipelines | Start of G3.1 | Move, vendor or reference from the original repository |
| Target platforms and signing | Start of G8 | The reference ships unsigned side-load builds on GitHub Releases |
| Release channels | Decided December 11, 2026 | GitHub first, then a free Steam build after G8 |
| What a knocked-out human sees, and whether they can send messages | Decided December 11, 2026 | Two match options while another human is still playing: own view by default, or every side; and messages off by default, or on ([multiplayer-v1.md](multiplayer-v1.md)) |
| Build and Forces console tabs | Decided December 11, 2026 | Added to G4 as G4.4, new work beyond reference parity (10 to 20 hours) |
| Stabilization reserve size | Decided December 11, 2026 | A true 20% of the phase total, now 85 to 155 hours |
| G7 fallback if the calendar slips | Decided December 11, 2026 | Stop at a plainer 3D look, not 2D |

---

## Estimated Timeline

Low confidence beyond G2. The ranges below are anchored on September's measured velocity and the reference's size; they will be replaced at the G2 gate.

| Phase | Hours | Weeks at 9.5 h/wk | Weeks at 6.9 h/wk |
|---|---|---|---|
| G0: Close-Out and Learning | 20 to 33 | 2 to 4 | 3 to 5 |
| G1: UI Design | 15 to 25 | 2 to 3 | 2 to 4 |
| G2: Foundation Spike (gate, capped) | 42 to 50 | 5 | 6 to 7 |
| G3: Core Port to Parity | 154 to 283 | 16 to 30 | 22 to 41 |
| G4: Client Parity | 90 to 170 | 9 to 18 | 13 to 25 |
| G5: Tactical Battle Presentation | 25 to 45 | 3 to 5 | 4 to 7 |
| G6: Networked Multiplayer | 25 to 45 | 3 to 5 | 4 to 7 |
| G7: Visual Pass (capped) | 40 to 80 | 4 to 8 | 6 to 12 |
| G8: Packaging and Distribution | 20 to 35 | 2 to 4 | 3 to 5 |
| G9: Stabilization reserve (20%) | 85 to 155 | 9 to 16 | 12 to 22 |
| **Total** | **about 515 to 920** | **about 54 to 97** | **about 75 to 133** |

**Read this honestly.** At September's pace this is one to two and a half years. It is probably too high, because velocity has risen since September, but nobody knows by how much. That is what G2 is for.

**Deferral options if the calendar slips:** G5 (tactical presentation) can follow G8; the rules still run in the core. G7 can end early at its hypothesis test, or stop at a plainer 3D look. G6 can ship after G8 as an update. G8 cannot be dropped: a distributable build is the endpoint.

**The next checkpoint that matters is the G2 gate.** If it passes, the port proceeds on measured numbers. If it fails, the Electron build stays the game and the spike is the story.
