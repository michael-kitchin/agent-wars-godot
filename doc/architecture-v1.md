# Architecture

*Version 1.0, December 2026. Target design for the Godot port. The solution, the map packs and their loader, hex geometry, terrain cover rules, the match state with its opening units, the end of turn rules, movement, standing orders, fog of war, control, production, fortifications, credits, mercenaries, seat edits and seat views, a host that plays the real match, and the guardrail checks are built. Combat, air power and weather are ported, and the AI's own order rules, cargo orders and tactical battles are not. Sections that say "as built" describe the code, and the rest is target design.*

This document describes how the Godot port is put together: which projects exist, who owns the game state, how clients and the host talk, how work is split across threads, and how the port is checked against the reference build. The multiplayer rules that sit on top of this design are in [multiplayer-v1.md](multiplayer-v1.md). The phases that build it are in [devleopment-plan-godot-v2.md](devleopment-plan-godot-v2.md).

When this document and the code disagree after code exists, the code wins and this document is corrected ([README.md](README.md)).

---

## Design Rules

These rules do not bend. Everything else in this document may change as the port learns.

1. **`AgentWars.Core` has no reference to Godot.** It is tested with `dotnet test` and no engine in the loop.
2. **One host owns the game.** Only the host mutates authoritative state. Only the host rolls dice, calls models, and writes the database.
3. **Every seat is a peer.** A seat is human or AI. No code path assumes a single human seat. A single-player match is a host with one human seat.
4. **A client sees only its seat's view.** The host never sends a client state its seat may not see. Fog of war is enforced by what is sent, not by what is drawn. The match's rules say what a seat may see: fog can be off, and a seat that is observing or whose match has ended may see every side ([multiplayer-v1.md](multiplayer-v1.md)).
5. **The Godot project is presentation and input.** It renders seat views and turns input into requests. It holds no rules.

---

## Solution Layout

| Project | Contents | Depends on |
|---|---|---|
| `AgentWars.Core` | Game state, rules, the turn lifecycle, map packs, pre-computation, the briefing generator, the AI tool services, the commander pool and OpenRouter client, persistence, recording, statistics | .NET, pocketken.H3, Microsoft.Data.Sqlite |
| `AgentWars.Host` | The host session, seat management, the protocol, transports, the headless host entry point. Built as an executable with three modes: local, host and join | `AgentWars.Core` |
| `AgentWars.Presentation` | Presentation logic with no Godot types: labels, tooltip text, popup placement, chart series, replay stepping. The reference keeps this logic in `src/shared`. | `AgentWars.Core` |
| `AgentWars.Guardrails.Tests` | Checks over the repository itself: the naming contract, the project references, the geometry library boundary and the notices | Roslyn, not the projects it checks |
| `AgentWars.Core.Tests` and sibling test projects | Unit tests, ported reference tests, parity tests against reference recordings, H3 golden tests | The project under test |
| `AgentWars.Godot` | The Godot 4.7 .NET project: scenes, rendering, input, UI, camera, the client side of the protocol | `AgentWars.Host`, `AgentWars.Presentation` |
| `tools/` | Data pipelines (terrain, regions, weather, naming, basemap), reference export helpers | Python, as in the reference |
| `data/generated/` | Generated map, terrain, weather, naming, basemap and elevation packs | Committed as zips with `SHA256SUMS`, and built by `tools/` |
| `reference/` | Recordings and golden data exported from the reference build, described in [reference/README.md](../reference/README.md). It holds the H3 golden files (`h3/`), the reference's loaded maps and starting positions (`scenarios/`), the strategic rules exported from the running reference (`strategic-rules/`), and small extracts of two recorded matches (`recordings/`) | Built in G0.1 and G3.2 |
| `learning/` | `HexToy`, a disposable Godot .NET toy that taught the toolchain in G0.2. It is not part of the port, and nothing references it | Nothing in the port |

Every project targets `net10.0`, except the disposable toy in `learning/`. The solution and the strict analyzers are in place.

### What Each Project Holds So Far

Anything in the table above that is not listed here is target design.

- **`AgentWars.Core`:** the logger, the seat list, the commander pool with a scripted commander, and these folders:
  - `Geometry` (see Hex Geometry as Built) and `Terrain`, which holds the cover rules of [combat-rules-v4.md](combat-rules-v4.md) §4.9 and the terrain kinds.
  - `Randomness`, with one random source for each purpose, a replay version and the stable hash (see Randomness as Built).
  - `Maps`, which loads a map from the packs into an immutable `GameMap` (see Map and Data).
  - `Units`, with the unit types, unit IDs, game sizes and unit caps, and `Seats`, with seat IDs, side codes and nickname cleaning.
  - `State`, with the `MatchState`: its seats, units, control, infrastructure, production, fortified cells, standing orders, phase, turn number and result. A seat holds its credits, hire orders, intel and unit number sequences. A hex that nobody controls has no entry in the control map, which is not the same as Neutral control.
  - `Scenarios`, where `MatchSetup.Create` is the only public way to start a match: it resolves the seats, places the opening units, picks where each unit was born, and decides who controls what.
  - `Movement`, with the one-turn destinations of a unit, the route planner and the hexes that moves cross.
  - `Orders`, which assigns, refreshes and follows standing orders and checks every kind of explicit order (`OrderRules`).
  - `Bonuses`, with the bonus levels, the calendar, weather and tech rules, and `Combat`, with the die rolls, losses, fortification fights and each step of a turn's combat (`TurnCombat`).
  - `Production`, with what a hex can build, the build queues, control after movement, and the production pass with its fortifications and credits.
  - `Mercenaries`, with prices, hire orders, payroll, desertion and dismissal.
  - `Fog`, with what each seat sees and remembers, and the perspective that rules use in place of the whole state.
  - `Outcomes`, with the home loss count, the end of turn rules, the knockout consequences and the win rules, all of them pure functions.
  - `Turns`, where `TurnLifecycle` is the only code that changes a match's phase, turn number or result, and `StrategicTurn` resolves a whole turn: the orders of every seat merged with its standing orders, combat, moves, control, production, payroll, hiring and the end of turn rules.
  - `Edits`, where `SeatEdits` applies one edit of a seat (standing orders, build queues, hires, dismissals) and checks one explicit move.
  - `Views`, where `MatchViewProjection` builds the view of one seat and `ViewJson` writes it.
  - `Commanders`, with the commander pool, the scripted commander and `ScriptedPlay`, the one scripted plan that the scripted AI seats and the scripted players share.

  Units fight: a whole turn runs missiles, strikes, drops, ranged fire, head-on contact, moves, ferries, melee and sieges before control.
- **`AgentWars.Host`:** the session, the protocol, both transports and the console program.
- **`AgentWars.Presentation`:** `Map`, which is display math that no rule reads. It aligns longitudes for a flat map, finds the longitude interval and bounding box of a set of hexes across the 180° meridian, and builds the extent key that tells the camera when to refit. The reference keeps the longitude it draws around in module variables. Here it is a `DrawReference` object that its owner holds, because several clients can share one process.
- **`AgentWars.Godot`:** a shell.
- **`tools/`:** `generated_packs.py` checks, unpacks and zips the map packs. The five pipelines are `terrain_pipeline`, `weather_pipeline`, `regional_pipeline`, `basemap_pipeline` and `naming_pipeline`, each with its own tests and README, and [terrain-pipeline.md](terrain-pipeline.md) describes what they build. `check_scene.py` is the load check of the Godot client: it runs the client headless and fails on an error line, a nonzero exit code or a missing ready line.

### Project Boundaries

The split between `Core`, `Host` and `Presentation` may collapse into fewer projects if it turns out to cost more than it saves. The rule that matters is that none of them references Godot.

---

## State Ownership

- **Authoritative state lives in memory on the host,** owned by one game service. Only that service mutates it.
- **Seat views are projections.** After each state change, the host builds one immutable view per seat: what that seat can see under fog, its own orders and queues, its messages, and the match facts every seat may know. A view is plain data.
- **SQLite is persistence, not the working store.** At each turn boundary the host hands a database worker an immutable copy of the state to write behind play. AI memory, consultation logs and recordings go through the same worker.
- **Save is flush, then copy.** Saving waits for pending writes, then copies the database with SQLite's online backup. Loading restores the file and rebuilds the in-memory state.
- **Randomness belongs to the host.** Every draw goes through one interface, with a seeded implementation for play and a replay implementation for tests. Clients never roll. The reference does not use one generator: it makes a seeded one for each purpose, such as combat, head-on contact or mercenary order, and two draws are unseeded (the match seed itself, and which agreements to store past a cap). The port keeps the same purposes and seeds, so its draws can be compared with the recordings. See Randomness as Built below.

This keeps database marshaling and model calls off the UI's critical path, which the v1.1 plan identified as the cause of UI freezes in the reference build.

### Randomness as Built

`IRandomSources` opens a stream of draws for a purpose and a seed, and `IRandomSource` is one such stream. The purposes are in `RandomPurpose`: combat, head-on contact, fortification placement, mercenary order, doctrine, battle placement, the game seed and agreement limits.

- **Play.** `SeededRandomSources` uses the reference's mulberry32 generator, so a seed gives the same draws in both builds. The two unseeded purposes, the game seed and agreement limits, use `UnseededRandomSource`.
- **Order of draws in a turn.** The merge draws nothing. One combat stream runs through missiles, strikes, drops, ranged fire, melee and sieges, each head-on contact has a stream of its own, and production, payroll and hires open theirs after control. Seats are merged in seat order, then Neutral, and explicit rows go in text order of their units, so the order in which a client lists its orders changes no draw.
- **Replay.** `ReplayRandomSources` plays a `RandomDrawLog` back, and fails when the code opens streams or draws in another order than the log. It is built, but nothing runs it with a recording yet, because the extracts in `reference/recordings/` hold no draws.

**Anti-pattern warning:** This needs a request queue and `async` methods, not an actor framework, a job system or a message bus. If a threading abstraction takes more than a page to explain, it is too big.

---

## Host, Clients and the Protocol

### Sessions and Seats

A match is a **host session** with a seat list of two sides up to the map's maximum: six on the global map and three to six on a regional map, where the reference never allows more than four ([multiplayer-v1.md](multiplayer-v1.md), How Many Sides). Each seat has a kind (human or AI), a side, a nickname, and for an AI seat its commander settings: model, key, reasoning, provider and doctrine. A human seat may be **claimed** by one connected client or be **vacant**. An AI seat is driven by the host's commander pool.

**As built,** a seat has a neutral ID (`seat1` to `seat6`), a kind and a nickname. The ceiling of six, `SeatList.MaxSeats`, is shared by every map, and each map's own maximum is `MapProfile.MaxSides`, checked when a match is created. The ID never says whether the seat is human or AI.

A match's seat (`MatchSeat`) also has a side code, a home region, a doctrine for an AI seat and its knockout state, and keeps the order that the host gives. Side codes are `h1` to `h6` for humans and `a1` to `a6` for AIs, each numbered in seat order.

The host session's own seats do not carry these yet.

### The Host Session as Built

Built today, in `AgentWars.Host/Sessions`:

- **One event queue.** `HostSession.RunAsync` is the only code that touches the match. It reads one bounded queue of events (client attached, request received, client dropped, consultation settled) and handles them one at a time, so nothing needs a lock.
- **One reader and one writer for each client.** The reader posts requests, then a drop event when the connection ends. The writer sends from a bounded queue of 256 messages. A client whose queue fills is cut off, so a slow client cannot stall the loop. A view that has not been sent yet is replaced by a newer one instead of taking another place in the queue, so requests from one client cannot get another client cut off. Any failure in one connection drops that client only.
- **The match.** `HostedMatch` owns the map, the `MatchState` and the random sources, and is the only class that changes the state. It applies edits, checks orders (`FindOrderProblem` for a human's whole Ready, `ApplyAiPlan` for an AI's rows one by one, both through `OrderRules`), resolves each turn with `StrategicTurn`, and ends the match at the turn limit with `TurnLifecycle.EndByHost`. `HostSession` keeps connections, seats and the moves that each seat committed. A seat's kind comes from the seat list and never from the state. Every hosted match is small, has fog of war, and ends when one side is left or the turn limit passes.
- **The commander pool.** `AiConsultations` starts one consultation for each AI seat that is still in the match, against a deadline in `AgentWars.Core`, off the loop, and each posts its plan as an event. A timeout or a failure counts as an empty plan, and the host drops the bad edits and moves of a plan one by one and logs each without private data.
- **Edits.** An edit changes the state at once, through `SeatEdits`, and is answered to its own seat only. Only a dismissal can change what other seats may see, so only it sends every seat a new view. An edit is refused while the seat is Ready, for an old turn, and from a seat that is out.
- **The host decides the seat.** Only the claim request names a seat. Every other request is for the seat the connection holds.
- **Waiting rules.** The first turn waits until every human seat has been claimed once. After that a turn resolves when every seat has committed, is a vacant human seat, or is knocked out. If every human seat is vacant, the match plays on without them. The Pause on disconnect match option will replace that ([multiplayer-v1.md](multiplayer-v1.md), The Turn With Several Humans).
- **Resolution order.** The turn resolves seats in the order of the match's seat list, not arrival order, so the same seed and moves give the same result.
- **The end of a match.** After the last turn or an earlier result, each seated client gets its final view. The host then waits up to two seconds for the clients to close before it closes the connections itself. A cancelled match does not wait.

### The Protocol

Clients and the host exchange a small set of messages. The reference has 79 IPC channels (`src/shared/ipc/channels.ts`): 76 requests from its screen and 3 messages pushed from its main process (two deferred consultation results and the OpenRouter log). That list is the starting inventory for the protocol, regrouped by purpose rather than ported one to one. The reference's screen mostly pulls state; the port's host pushes each seat's view.

| Direction | Message kinds |
|---|---|
| Client to host | Join and claim seat, new-game and option changes (host seat only), order edits, Ready and un-Ready, battle beat commits and exit, messages to other seats, save (host seat only, and the file stays on the host), commander settings (host seat only, and only in-process, so no key crosses a socket), replay and chart requests |
| Host to client | Seat view after each change, resolution playback for the turn, consultation progress per AI seat, messages addressed to that seat, battle offers and beat playback, match end and results |

Every request is validated on the host, as the reference validates IPC payloads today. A client that sends an order for a unit its seat does not own gets an error, not a state change.

### Transports

The protocol has two transports behind one interface:

- **In-process** for single-player and for tests. The host runs in the client's process and messages are method calls on immutable records.
- **Socket** for networked play. The host runs inside one player's game (a listen host) or as `AgentWars.Host` with no window (a dedicated host). The release puts both programs in each platform's download. Messages are serialized as JSON. Start with LAN and direct connection.

Godot's own high-level multiplayer API targets real-time scene replication. A host-authoritative, simultaneous-turn game mostly needs plain messages, so the protocol uses its own small message layer and treats Godot networking as optional plumbing.

### The Protocol as Built

The messages are immutable records in `AgentWars.Host/Protocol`. Over a socket, each is a JSON object with camelCase names, and its `kind` field says which message it is:

| Direction | `kind` | Contents |
|---|---|---|
| Client to host | `claimSeat` | The seat to claim |
| Client to host | `edit` | The turn number and one edit: a standing order, a build queue, a hire or a dismissal, each with its own `kind` |
| Client to host | `ready` | The turn number and the seat's explicit orders for it: moves, ranged attacks, air strikes, ferries, air drops and missile launches |
| Client to host | `unready` | The turn number |
| Host to client | `seatView` | The seat's `MatchView`, and the public status of every seat |
| Host to client | `rejected` | A reason and one sentence of detail |
| Host to client | `matchEnded` | The seat's final `MatchView` |

**Edits.** The `kind` of the edit inside an `edit` message is one of these, and each is a record in `AgentWars.Core/Edits`:

| `kind` | What it does |
|---|---|
| `assignOrder`, `cancelOrder` | Gives a unit a standing order, or takes it away |
| `setQueue` | Replaces the whole build queue of a hex |
| `keepBuilding` | Turns Keep building on or off for a hex |
| `placeHire`, `removeHire` | Places an order to raise or rehire mercenaries, or withdraws one by its number |
| `dismissMercenary` | Dismisses a mercenary |

**Views.** Every seated client gets a new `seatView` after each accepted request, settled consultation, dropped player and resolved turn. The exception is an accepted `edit`: it is answered to its own seat only, unless it is a dismissal.

A `MatchView` holds the seat's own units, orders, queues, credits and hires, what it knows of control and fortifications, the other units in sight and, with fog on, its intel (see [multiplayer-v1.md](multiplayer-v1.md), Fog of War and Views). Each view is complete, so a client that reads slowly may get only the newest of several. The seat statuses in it give each seat's ID, kind, nickname and phase: vacant, planning or ready. A client with no seat gets no views.

**Ready.** There is no message for draft moves. A second `ready` in the same turn replaces the first.

- A `ready` with a bad move, or with two moves for one unit, is refused as a whole with the reason, so the player can fix it. The host drops bad moves one by one only for an AI plan ([multiplayer-v1.md](multiplayer-v1.md), Plans and Ready).
- A `ready`, `edit` or `unready` that names a turn other than the current one is rejected as a stale turn.
- An `edit` while the seat is Ready is rejected until the seat sends `unready`.
- A `ready` from a seat that is out commits nothing, and its edits are refused.

**Rejections.** A refused request changes nothing, and the client stays connected. The one exception is a build queue edit with entries that cannot be built there: the other entries apply, the rejection gives the reason for the first skipped entry, and the seat's new `seatView` follows it.

The reasons are in `RejectionReason`. A move for another seat's unit and a move for a unit that does not exist get the same text, so a rejection never reveals a hidden unit. A message that cannot be decoded is different: the host drops that client.

**Transports.** Both are behind `ITransport`:

- **Socket.** It sends one UTF-8 JSON message per line, at most 1 MB (`SocketLimits.MaxLineBytes`). The opening view of a six-seat global match with fog off is about 10 KB, and a view grows as hexes are explored, units are built and orders get longer routes. The largest late view measured, with fog on, every hex of the global map explored and held, every seat at its largest unit caps and 60-turn marches, is about 0.4 MB. A test keeps such a view below half the limit. The listener accepts connections from this machine only and has no sign-in, so any local client may claim any vacant human seat. A password and rejoin tokens come with play between machines ([multiplayer-v1.md](multiplayer-v1.md), Joining and Rejoining).
- **In-process.** It passes the same records through channels that have no limit. An in-process client that stops reading is not cut off, and its unread messages stay in memory.

---

## Threading Model

| Thread | Owns | Talks to others by |
|---|---|---|
| Godot main thread | Scene tree, rendering, input, UI | Sends requests through the client transport; applies received views with `CallDeferred` or signals |
| Host game service | Turn resolution, pre-computation, briefings, view projection | `async`/`await`; returns immutable results |
| Database worker | All SQLite access | One request queue, one writer |
| Commander pool | OpenRouter calls for every AI seat, run concurrently | `async`/`await` with per-seat deadlines and cancellation |
| Network I/O (socket transport only) | Reading and writing messages | Queues into the host or the client |

Godot's scene tree is not thread-safe. Nothing off the main thread touches a node.

**Concurrent AI planning is preserved.** As in the reference, AI consultations run while humans plan. The reference starts them once its one human's resolution playback finishes. The host can't wait on every client's playback, so it starts them when resolution and pre-computation finish. The turn resolves when every human seat is Ready and every AI consultation has settled or timed out.

---

## Map and Data

- **Packs.** The port reads the reference's generated packs from `data/generated/`. They are committed here as zips, byte for byte as at `v3.10.3`, with `data/generated/SHA256SUMS` listing the checksum of each. `GameMapLoader` reads the zips directly, and [terrain-pipeline.md](terrain-pipeline.md) says how. `python -m tools.generated_packs verify` checks them, and `unpack` extracts the JSON, which git ignores (decided December 12, 2026). The packs are terrain, regional manifests, weather, naming, road and rail, landmasses and the hillshade basemap. Formats change only when a pack is regenerated on purpose.
- **A loaded map is a value.** `GameMapLoader.Load` returns an immutable `GameMap`, and code receives the map as a parameter. Nothing holds a current map, because several matches can share one process. The weather, road and rail packs and the hillshade are not read yet.
- **H3.** pocketken.H3 replaces h3-js, behind the port's own types. See Hex Geometry as Built below.
- **One new pack: elevation.** The hillshade basemap is a set of shaded pictures with no heights in it, so the 3D map needs elevation tiles of its own (see Map Rendering below).
- **Rendering.** A tilted 3D map with real relief, decided December 11, 2026 and tested in G2.4 ([devleopment-plan-godot-v2.md](devleopment-plan-godot-v2.md)). See Map Rendering below.
- **The 180° meridian.** Draw every route, battle and selection correctly across it from the start. The reference still has two Known Deviations there.

### Hex Geometry as Built

`AgentWars.Core/Geometry` is the only code that may use an `H3` namespace, and a guardrail test enforces it, so nobody skips a fix below by accident. Everything else uses its types: `HexCell` and `HexEdge`, which are checked when text is parsed, and the functions in `HexGrid`, `HexLines` and `HexRange`. `default(HexCell)` is not a valid cell, so use a nullable cell for "none". A resolution outside 0 to 15, or a coordinate that is not finite, throws.

**Checked against h3-js.** The golden values exported from the reference (G0.1) cover the 18 functions the reference uses, and all 18 files pass. The library matches h3-js on 14 of them. `AgentWars.Core/Geometry` fixes the other four:

| h3-js function | How pocketken.H3 differs | Fix |
|---|---|---|
| `gridDisk` | The same cells, in a different order in some disks that hold a pentagon. The order decides ties in path searches | `HexGrid.Disk` rebuilds the C library's order |
| `gridDistance` | Returns -1 where h3-js throws | `HexLines.Distance` returns null |
| `gridPathCells` | Gives some different paths, and an empty path where h3-js throws | `HexLines.StraightPath` does its own rounding and returns null |
| `originToDirectedEdges` | Returns a zero entry for a pentagon's missing edge | `HexGrid.EdgesFrom` leaves it out |

**One h3-js bug is copied on purpose.** Its `gridPathCells` ignores an error from the C library. A line that starts at a pentagon and crosses its missing wedge therefore ends early, in a half-built cell of base cell 0. The reference game uses that result, so `HexLines.StraightPath` gives it too. A path's last cell may not be its destination.

**Distances across faces.** H3 cannot measure a pair of cells that are far apart on the icosahedron, which is most pairs on the global map. `HexRange` answers distance, path and range for any pair at one resolution:

- **Order.** It asks `HexLines` first, then runs a breadth-first search from the origin. The search visits neighbors in `HexGrid` order and stops at the destination, so it gives the reference's fallback answers.
- **Limits.** When H3 cannot measure a pair, a distance or a path ends at 64 steps, as in the reference, and is null beyond that. A range check stops at its own range, which may be more than 64, so a short range to a far cell stays cheap.
- **Cache.** One cache of searches by origin (256 origins or 200,000 cells) replaces the reference's three. Threads can share it, and it never changes an answer.

**Resolutions are a value.** `MapResolutions` carries a map's strategic and tactical resolutions, 1 and 4 on the global map. Code that needs them takes the value as a parameter. Do not add a static current map, because the host, a client and parallel tests can share one process.

### Raw Source Data

The raw data behind the packs is kept on the owner's machine in `F:\Data`, outside every repository. When something needs a resolution or a mix of fields that a pack does not have, look there before downloading or approximating anything.

| Source | Where in the folder | What it holds | Finest grid |
|---|---|---|---|
| GMTED2010 | `gmted2010/` | Elevation. Mostly breakline emphasis (`bln075`), with systematic subsample (`dsc075`) where that is missing and `dsc300` for Antarctica | 7.5 arc-seconds, about 230 m. Antarctica is 30 arc-seconds |
| EarthEnv land cover | `consensus_full_class_1.tif` to `_12.tif` | Percent cover for each of 12 classes, from 56°S to 90°N | 30 arc-seconds, about 1 km |
| EarthEnv topography | `elevation_`, `slope_` and `tri_` files | Elevation, slope and ruggedness, as minimum and maximum, from 56°S to 84°N | 2.5 arc-minutes, about 5 km |
| CHELSA V2.1 | `chelsea/` (spelled that way) | Monthly mean temperature and precipitation, 1981 to 2010. No other climate fields | 30 arc-seconds, about 1 km |
| Natural Earth 10m | `ne_10m_*` | Coasts, oceans, lakes, borders, places, urban areas, roads, rails, airports, ports and named regions | Vector, for 1:10 million maps |

**How the pipelines find it.** They use `F:/Data` unless told otherwise: `--data-root` for most commands, `--gmted-dir` for GMTED2010, the `CHELSA_DIR` environment variable for weather, and a field in the terrain pipeline's `config.py` for classification. The pipeline README files give the details.

**Rules for using it:**

- Treat the folder as read-only, and never commit anything from it.
- The committed packs must be enough to build, test and play. A fresh clone and the automatic checks never need this folder.
- A finer output grid than the source adds file size, not detail. GMTED2010 supports about zoom 9, and land cover stops near 1 km.
- Data the rules read, such as terrain classes and weather, must stay as the reference generated it until the core passes its parity gate. Data that only the client draws may be regenerated at any time.
- Some files in the folder must not be used. [licensing-and-data-v1.md](licensing-and-data-v1.md) names them.

---

## Map Rendering

*Target design, tested in G2.4. Nothing is built yet. The look is in [ux-specification.md](ux-specification.md), Map Look.*

Relief needs geometry. A shaded picture under a tilted camera has no silhouettes, and nothing for a token to hover over. The port ships heights, not meshes, and raises a plain grid when it draws.

### Elevation Tiles

A new step in the basemap pipeline, in this repository's copy under `tools/`, reads the GMTED2010 elevation the hillshade is built from and writes tiles of 16-bit heights in meters, in the same tile grid and zip layout as the hillshade packs. The sources never ship: they're about 30 GB (see Raw Source Data above).

One heightmap for each map isn't enough. A battle can open on almost any land hex, and its cells are 343 times smaller than strategic ones. A 2,048-pixel heightmap of Western Europe has about 1.3 km per pixel, which is five samples across a battle cell. So each map has two levels:

| Map scale | Strategic hex, flat to flat | Battle cell | Strategic level | Battle level |
|---|---|---|---|---|
| Global (resolution 1) | About 840 km | About 45 km (resolution 4) | Zoom 4 to 5 | Zoom 6 to 7 |
| Larger regions (resolution 2) | About 320 km | About 17 km (resolution 5) | Zoom 5 to 6 | Zoom 7 to 8 |
| Smaller regions (resolution 3) | About 120 km | About 6.5 km (resolution 6) | Zoom 6 | Zoom 8 to 9 |

Sizes are H3 averages. Zooms are starting points for G2.4.

Measured for Western Europe, losslessly compressed: 1.1 MB at zoom 6, 15 MB at zoom 8 (about 400 m per pixel, 16 samples across a battle cell) and 55 MB at zoom 9 (about 200 m). The whole world is 19 MB at zoom 5. The hillshade packs total 373 MB today, so zoom 9 for every smaller region would probably outweigh everything else the game ships. Start at zoom 8, and go finer only if a battle looks flat or blocky.

- **Water comes from the water mask, not from height.** GMTED2010 has land below sea level (the Netherlands, for example), so a water plane at height zero would flood it. Water cells are set flat.
- **Load heights as raw 16-bit values.** Godot's PNG importer keeps only 8 bits per channel, which turns slopes into steps. The client reads the tile bytes itself and builds an `Image` in a 16-bit or floating-point single-channel format.

### Relief

- **The mesh.** Flat grid meshes in chunks. A vertex shader raises each vertex from the heightmap and derives the normals from the same heights.
- **Culling.** Godot culls by the flat mesh's bounds, because it doesn't know what the shader does. Each chunk sets `custom_aabb` to its raised height, or hills vanish at the screen edge.
- **Detail.** Start with one grid of about 2,048 by 1,024 vertices and no levels of detail. If it misses the frame rate, reduce the grid, then consider levels of detail or the Terrain3D plugin (MIT). Its release v1.1.0 (October 2026) lists support for Godot 4.5 to 4.8 and C# bindings. Neither that nor a world this size has been tested here.
- **Lighting.** The engine lights the surface, over plain terrain colors. The hillshade isn't used as the 3D map's texture, because its shadows are painted in and the surface would be shaded twice.

### Exaggeration

True scale looks flat: the Alps are under 5 km high, and a Western Europe hex is 120 km across. Each map scale has a Default exaggeration, set in the shader and tuned in G2.4. The prototype boards use about 30 times on the global map and about 3.5 times in its battle.

| Scale | Strategic map, Default | Battle, Default |
|---|---|---|
| Global (resolution 1, battles at 4) | 30 | 3 to 4 |
| Larger regions (resolution 2, battles at 5) | 15 | 2 |
| Smaller regions (resolution 3, battles at 6) | 10 | 1 to 2 |

Smaller hexes need less, because the same mountain fills more of the hex.

The player's Relief exaggeration setting ([ux-specification.md](ux-specification.md), Map Look) picks the value from the Default: Off uses 1 (true heights), Default uses the table, and High doubles it. The setting belongs to the client and never reaches the host. When it changes, the shader value, the heights on the CPU and the chunks' culling bounds change together, or tokens and picking come apart from the ground. No mesh or tile is rebuilt.

### Heights on the CPU

The client keeps the drawn level's heights in memory as well as on the graphics card, multiplied by the same exaggeration. One function, height at a point, serves everything that isn't terrain:

- **Picking.** March the mouse ray across the heights to the first hit, convert that point to latitude and longitude, and ask H3 for the cell. Intersecting a flat plane picks the wrong hex on any slope.
- **Tokens and stacks** hover a fixed clearance above the highest ground under their footprint, so a ridge never cuts through one.
- **Terrain hints** stand on the surface.
- **Order arrows, ranges and labels** follow the surface with a small clearance.

Hex borders, territory tint, fog and highlight are drawn by the terrain shader, from a baked cell-ID texture and a per-cell state texture, so they lie on the relief without geometry of their own.

### Terrain Hints

Trees, dunes, ice and the rest are instanced meshes (`MultiMesh`), one batch per hint kind and map chunk, because Godot shows or culls a batch as a whole. Positions come from a seed fixed by the cell ID, so a hex looks the same every time. The classes come from the terrain packs, as the rules see them. Hints are decoration: they never take a click, and no rule reads them.

### Battles

When a battle opens, the client cuts a heightmap for the battle hex and its three rings of neighbor cells out of the battle tiles, and draws it with the same shader, tokens and picking at the battle's own exaggeration.

### What Stays Out of the Core

Elevation is presentation only. Rugged and mountain cells still come from the terrain packs, which the rules read. `AgentWars.Core` never loads a heightmap, and a dedicated host doesn't need the elevation packs.

---

## AI Layer

The hybrid AI is ported as it ships in the reference: pre-computation, a briefing (natural language, Markdown tables, attention flags and the ASCII hex map), event-driven or every-turn consultation, read tools during the consult, one JSON order envelope per reply, standing orders between consults, operations, postures, campaigns, messages, stances, agreements and propaganda. The reference documents for it are `doc/hybrid-ai.md`, `doc/ai-tools.md`, `doc/commander-messages.md` and `doc/ai-commander-prompts/`.

Two things change with multiplayer:

- **The host pays.** Every AI seat's model is called from the host with that seat's key, wherever the human players are.
- **Messages are between any two seats.** The reference's rule that an AI commander's messages and prompts name "the player" becomes "a human seat," of which there may be several ([multiplayer-v1.md](multiplayer-v1.md)). The new wording is used only in a match with more than one human. With one human or none, prompts and briefings keep the reference's exact text, so they can be compared with the recordings.

---

## Verification Against the Reference

The reference build supplies data, not code.

- **Recorded turns.** The reference writes everything a turn needs when `AGENT_WARS_RECORD_FULL_DETAIL` is on. The flag is off by default, so only matches recorded with it count as reference matches (G0.1). There are two, both global matches that have no end, one with fog off and one with fog on, and `reference/recordings/` holds extracts of them. The table below lists what each turn holds, and the reference's `doc/match-recording.md` at tag `v3.10.3` defines each event.
- **Rules and whole turns exported from the reference.** `reference/strategic-rules/` holds the moves, routes, production passes and three scripted matches that the running reference produced. `TurnParityTests` plays the three matches turn by turn and compares the whole state after each one.
- **Replay with recorded draws.** Not used yet. The replay RNG returns the recorded draws in order. If the port asks for a draw at a different point than the reference did, the test fails there, which exposes a step-order bug.
- **Maps and starts are compared with the reference itself.** `reference/scenarios/` holds the 24 maps that the reference loads and the 35 matches that it starts, exported by running its engine. `ScenarioParityTests` loads each map and starts each recorded match, and compares the units, their birth fields and the control hex by hex. It covers the start, not a turn.
- **Exact comparison.** Movement, control, production, casualties, infrastructure and briefing text are compared exactly, briefing text after whitespace normalization.
- **Invariants.** Unit caps, casualty order, infrastructure permanence and cargo loss at sea are also tested as invariants.
- **Ported tests.** The reference's main and shared tests are ported with the code they cover, where they test behavior. Tests that check TypeScript source text are not ported.

### Limits of the Whole-Turn Comparison

Every turn of the three exported matches and of the two recorded ones agrees with the port. That comparison has these limits:

- **Turn report texts are not compared.** The state after a turn is. The committed reference data holds no report texts, so only the port's own tests check `TurnReport`.
- **Individual random draws are compared in the replay tests.** Every combat draw of the 87 reference turns, the head-on draws and the melee dice match in order. The draws of production, payroll and hires are compared through their results, such as which cells are fortified and which hire order is filled first.
- **A recorded turn is compared whole.** It starts from the recorded state with the recorded orders, hire orders and intel, and runs from combat to the intel refresh with the recorded battle hex. The surviving fortifications and weather no longer limit it.
- **The battle and cargo boundary.** A hex that the recording fought out in a tactical battle is left to that battle, so the port keeps its units and the comparison takes the recorded hex as an input. The recorded hire orders are fed in the order the reference placed them across seats, because the port sorts them by seat and number. Cargo is compared by the pairs only one side has: 48 pairs over both matches only in the recording, which the AI's operations boarded at the end of a turn, and 15 only in the port, which they landed. For each pair, both units live and stand on the same hex.
- **The exported turns hold no AI operations.** Operations need their own comparison ([devleopment-plan-godot-v2.md](devleopment-plan-godot-v2.md), To Settle in G3.5).

### What a Recorded Turn Holds

This is what a full-detail recording holds. The committed extracts hold less ([reference/README.md](../reference/README.md)).

| Part of the turn | Recorded as |
|---|---|
| Starting state | `resolution_input`, read just before the turn or beat resolves |
| Random draws | `random_draws`: one list in call order across all of the reference's generators, with each draw marked by its generator |
| Each seat's view | After each frame, `seat_view` for an AI seat and `view_snapshot` for the human one |
| Consultations | `consultation_exchange`: the state the briefing was built from, every request and every reply |
| Strategic orders | `orders_committed`, one for each seat that has orders |
| Battle orders | `tactical_orders_committed` for the human, and `storedDrafts` in that beat's `resolution_input` for a commander |
| What happened | The other events |
| End state | The next frame |

---

## Guardrails for Agents

The reference's agent guardrails are specific to TypeScript and npm: custom ESLint rules, a naming check, an import-cycle check, a renderer type-check baseline and a third-party notices check. The port needs equivalents before agents write much code:

- Roslyn analyzers with warnings as errors. These are in place for every project through `Directory.Build.props`. The `.editorconfig` is not.
- A naming check against the C# naming contract in [naming-conventions.md](naming-conventions.md). **Built:** `AgentWars.Guardrails.Tests` reads every C# file with Roslyn and fails on a bad name, a banned suffix, a plan or map layer number, a namespace that differs from its folder, or a file without a type of its own name.
- A Godot check. **Built:** `Directory.Build.targets` fails the build of every `AgentWars.*` project except the client with error `AW0001` when a Godot assembly reaches it, directly or through another project or package.
- A project reference check. **Built:** `AgentWars.Guardrails.Tests` compares each project's project references with a fixed table, and fails when a project is not in the table.
- A geometry library check. **Built:** `AgentWars.Guardrails.Tests` fails when a file outside `AgentWars.Core/Geometry` uses an `H3` namespace.
- A notices check for NuGet packages, vendored files and datasets. **Built** in `AgentWars.Guardrails.Tests/Notices`, as [licensing-and-data-v1.md](licensing-and-data-v1.md) describes. `THIRD-PARTY-NOTICES.md` is still written by hand.
- GitHub Actions that build and test every pull request on Windows and Linux. **Built:** `.github/workflows/checks.yml` builds the solution, runs every test project, verifies the map packs and runs the Python tests of `tools/`. `global.json` fixes the .NET SDK version, so it and a developer's machine apply the same analyzer rules. It does not run the Godot load check.
- The coding rules in `.cursor/rules/`, adapted from the reference and extended with Godot 4.7 C# rules. These are in place.
