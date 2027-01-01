# Architecture

*Version 1.0, December 2026. The design of the Godot port. Sections that say "as built" describe the code, and the rest is target design. [../AGENTS.md](../AGENTS.md), The Project, says what the game can do today, and [devleopment-plan-godot-v2.md](devleopment-plan-godot-v2.md) says what comes next.*

This document describes how the Godot port is put together: which projects exist, who owns the game state, how clients and the host talk, how work is split across threads, and how the port is checked against the reference build. The multiplayer rules that sit on top of this design are in [multiplayer-v1.md](multiplayer-v1.md). The phases that build it are in [devleopment-plan-godot-v2.md](devleopment-plan-godot-v2.md).

When this document and the code disagree after code exists, the code wins and this document is corrected ([README.md](README.md)).

---

## Design Rules

These rules do not bend. Everything else in this document may change as the port learns.

1. **`AgentWars.Core` has no reference to Godot.** It is tested with `dotnet test` and no engine in the loop.
2. **One host owns the game.** Only the host mutates authoritative state. Only the host rolls dice, calls models, and writes the database.
3. **Every seat is a peer.** A seat is human or AI. No code path assumes a single human seat. A single-player match is a host with one human seat. The one deliberate exception is a move for a unit aboard a carrier, where the port keeps the reference's different rules for human and AI seats ([multiplayer-v1.md](multiplayer-v1.md), Boarding and Going Ashore).
4. **A client sees only its seat's view.** The host never sends a client state its seat may not see. Fog of war is enforced by what is sent, not by what is drawn. The match's rules say what a seat may see: fog can be off, and a seat that is observing or whose match has ended may see every side ([multiplayer-v1.md](multiplayer-v1.md)).
5. **The Godot project is presentation and input.** It renders seat views and turns input into requests. It holds no rules.

---

## Solution Layout

| Project | Contents | Depends on |
|---|---|---|
| `AgentWars.Core` | Game state, rules, the turn lifecycle, map packs, pre-computation, the briefing generator, the AI tool services, the commander pool and OpenRouter client, persistence, recording, statistics | .NET, pocketken.H3, Microsoft.Data.Sqlite |
| `AgentWars.Host` | The host session, seat management, the protocol, transports, the headless host entry point. Built as an executable with four modes: local, host, join and dedicated | `AgentWars.Core` |
| `AgentWars.Presentation` | Presentation logic with no Godot types: labels, tooltip text, popup placement, chart series, replay stepping. The reference keeps this logic in `src/shared`. | `AgentWars.Core` |
| `AgentWars.Guardrails.Tests` | Checks over the repository itself: the naming contract, the project references, the geometry library boundary, the notices, the Godot scripts' `.uid` files, the lifetime of the client's Godot collections and the line endings of text files | Roslyn, not the projects it checks |
| `AgentWars.Core.Tests` and sibling test projects | Unit tests, ported reference tests, parity tests against reference recordings, H3 golden tests. Helpers that several test projects use, such as `RepositoryPaths`, `TemporaryFolder` and `PackFolder`, live in `AgentWars.Core.Tests/Support` and are compile-linked into the others | The project under test |
| `AgentWars.Godot` | The Godot 4.8 .NET project: scenes, rendering, input, UI, camera, the client side of the protocol | `AgentWars.Host`, `AgentWars.Presentation` |
| `tools/` | Data pipelines (terrain, regions, weather, naming, basemap), reference export helpers | Python, as in the reference |
| `licenses/` | The vendored license and notice files of the Godot engine and of the .NET runtime, which every export carries | Copied by `tools/export_client.py` |
| `data/generated/` | Generated map, terrain, weather, naming, basemap and elevation packs | Committed as zips with `SHA256SUMS`, and built by `tools/` |
| `reference/` | Recordings and golden data exported from the reference build, described in [reference/README.md](../reference/README.md). It holds the H3 golden files (`h3/`), the reference's loaded maps and starting positions (`scenarios/`), the strategic, combat, sealift and AI rules exported from the running reference (`strategic-rules/`, `combat-rules/`, `sealift-rules/` and `ai-rules/`), its talks (`talk-rules/`), its tactical battles (`battle-rules/` and `battle-ai/`), whole matches with battles (`battle-match/`), and small extracts of two recorded matches (`recordings/`) | Built from G0.1 on, with each piece of the core |
| `learning/` | `HexToy`, a disposable Godot .NET toy that taught the toolchain in G0.2. It is not part of the port, and nothing references it | Nothing in the port |

Every project targets `net10.0`, except the disposable toy in `learning/`. The solution and the strict analyzers are in place.

### What Each Project Holds So Far

Anything in the table above that is not listed here is target design.

- **`AgentWars.Core`:** the logger, with the rules that every program's log shares (`LogLines`: the time on each line and the hidden home folder, `BuildVersion`, `LogHeaders`: the form of the header line, and `LoggedFaults`: the mark that says a fault was logged with its stack), the seat list, and these folders:
  - `Geometry` (see Hex Geometry as Built) and `Terrain`, which holds the cover rules of [combat-rules-v4.md](combat-rules-v4.md) §4.9 and the terrain kinds.
  - `Randomness`, with one random source for each purpose, a replay version and the stable hash (see Randomness as Built).
  - `Maps`, which loads a map from the packs into an immutable `GameMap` (see Map and Data).
  - `Units`, with the unit types, unit IDs, game sizes and unit caps, and `Seats`, with seat IDs, side codes and nickname cleaning.
  - `State`, with the `MatchState`: its seats, units, control, infrastructure, rubble, production, fortified cells, standing orders, phase, turn number and result. It also holds the cargo rules: the slots of a carrier (`CargoSlots`) and the hexes where a ship loads and unloads (`TransportHexes`). A seat holds its credits, hire orders, intel and unit number sequences. A hex that nobody controls has no entry in the control map, which is not the same as Neutral control.
  - `Scenarios`, where `MatchSetup.Create` is the only public way to start a match: it resolves the seats, places the opening units, picks where each unit was born, and decides who controls what.
  - `Movement`, with the one-turn destinations of a unit, the route planner and the hexes that moves cross.
  - `Orders`, which assigns, refreshes and follows standing orders and checks every kind of explicit order (`OrderRules`), with boarding in `BoardingRules` and going ashore by a move in `AshoreRules`.
  - `Bonuses`, with the bonus levels, the calendar, weather and tech rules, and `Combat`, with the die rolls, losses, fortification fights and each step of a turn's combat (`TurnCombat`).
  - `Production`, with what a hex can build, the build queues, control after movement, and the production pass with its fortifications and credits.
  - `Mercenaries`, with prices, hire orders, payroll, desertion and dismissal.
  - `Fog`, with what each seat sees and remembers, and the perspective that rules use in place of the whole state.
  - `Outcomes`, with the home loss count, the end of turn rules, the knockout consequences and the win rules, all of them pure functions.
  - `Turns`, where `TurnLifecycle` is the only code that changes a match's phase, turn number or result, and `StrategicTurn` resolves a whole turn: Neutral's loaded transports prepared (`NeutralTransports`), the orders of every seat merged with its standing orders, boarding, combat, moves, control, production, payroll, hiring and the end of turn rules.
  - `Edits`, where `SeatEdits` applies one edit of a seat (standing orders, build queues, hires, dismissals, cargo slots) and checks one explicit move.
  - `Views`, where `MatchViewProjection` builds the view of one seat and `ViewJson` writes it.
  - `Recordings`, which opens a `.agentwars` file of the Electron game read-only, keeps the packed rows of its turns in memory and closes it. It then gives one turn at a time as the view of every side, the playback that leads into it and its sight lines (`MatchRecording`, `RecordingTurn`, `SightBeam`), and for a finished match each AI seat's model, effort, doctrine, cost, consultations and thinking time from the seats of the last snapshot (`RecordedCommanders`). It reads no prompt, reply or message, and writes nothing. It is a separate reader because the port's own match files differ (see Storage as Built).
  - `Commanders`, with the commander pool, the scripted commander and `ScriptedPlay`, the one scripted plan that the scripted AI seats and the scripted players share, with its fire in `ScriptedFire`, and the model-led commander (`IModelCommander`, `ModelCommander`, `ConsultRequest` and `ModelPlan`).
  - `Consultations`, with the workspace of a consultation, the decision to consult (`ConsultEvents`, `ConsultOpening`), the prompt, the tool and round loop (`Consultation`, which calls the model through `IModelCalls`) and a seat's own part of a state (`SeatPlanning`).
  - `Prompts` and `Briefings`, which write what a commander is told ([ai-commander-prompts/README.md](ai-commander-prompts/README.md)), and `CommanderTools`, with the tools that it can call ([ai-tools.md](ai-tools.md)).
  - `Replies`, which reads a commander's reply, applies its rows and choices and builds its orders.
  - `Campaigns`, with the campaign objective and the postures, and `Operations`, with the lifts and raids that run over several turns and their tick after each turn.
  - `Diplomacy`, with the messages, stances and agreements of a match (`MatchDiplomacy`), its options (`DiplomacySettings`) and what one seat may say and offer (`TalkGates`), and `Talk`, with the talks of the model-led seats before their orders (`TalkRound`). [commander-messages.md](commander-messages.md) has the rules.
  - `Battles`, with the tactical battle: `BattleStart` places it, `BattleBeat` plays a beat from each party's `BeatOrders` (the phases of fire, air, boarding, ferry, march and melee are in `Beats`, `Fire`, `Air` and `Movement`), `BattleOffers` works out who may fight after the strategic ranged phase, `BattleSession` keeps the battle in `MatchState.Battle`, and `BattleEnd` maps the sub-units back to strategic units. `Briefing` and `Tools` write the commander's prompt and answer its tools of a battle. `StrategicTurn` is split into `ResolveToMelee`, which pauses before melee, `Finish`, which goes on after a pause on the combat stream opened again, and `Continue`, which goes on with no pause on the stream the turn opened.
  - `Memories`, with what a commander keeps between turns (`CommanderMemory`), `Losses`, with the notes on lost units, and `Text`, with the JavaScript rules for numbers, sorting and JSON that the prompts depend on.
  - `Sight`, with the lines from each AI side's units to the units that they could see when the side planned (`SightCueStage`).
  - `ModelCalls`, with the OpenRouter client, and `Storage`, with the match file, its background writer and the recorder's table (see Model Calls as Built and Storage as Built).

  Units fight: a whole turn runs boardings, missiles, strikes, drops, ranged fire, head-on contact, moves, ferries, melee and sieges before control.
- **`AgentWars.Host`:** the session, the protocol, both transports and the console program. The console program's log reads like the client's: `HostDiagnostics` gives every line the local time and shows the home folder as `~` (`HostLogSink`, through Core's `LogLines`), writes the header line (`LogHeaders`), logs an error that nothing caught with its stack, and keeps `local`, `host` and `dedicated` runs in a file, `host-<UTC time>-<process id>.log`, in `AgentWars/logs` under the local application data folder or in the folder of `--logs` (`HostLogFile`: UTF-8 with `\n` line ends, readable while the host runs, the newest five kept, its path printed after the header). A joiner writes no file. A hosted match writes its file through `MatchDatabase`. `Saving` opens a saved match and decides what is written, and `Recording` makes the recorder's events ([save-files.md](save-files.md)). `Replay` cuts a recorded turn for the viewer that asks, with the fog of a seat or every side (`ReplaySteps`). It also lists the timeline of turns and battle beats for a viewer (`ReplayTimeline`, in the order of `AgentWars.Core.Timelines`) and builds any step of it, and keeps which people's seats saw each beat (`BattleSightIndex`, noted by the session as it writes each beat, and completed from the file before a loaded match serves anyone). It gives the process that hosts the match its in-process access to the file, to save a copy and to read turns (`MatchFileAccess`). `Sessions/ReplayRequests` serves the replay requests of the protocol. Two public types are the client's door into it:
  - `LocalMatch` (in `Runner`) starts a match inside the client's own process, on the map that the client already loaded. It has one human seat at the most, a commander for each AI seat, led by its model when the side has a model and a key and scripted otherwise (`SeatLeads.Led`), a match file, no turn count of its own, so the match ends by its victory rule, and a session that waits for an observer once no human plays.
  - `SeatClient` (in `Clients`) reads the host's messages on the thread pool and turns them into `ViewArrived`, `MessagesArrived`, `CommanderWordsArrived`, `MatchFinished`, `RequestRefused` and `ConnectionClosed` updates that a screen polls with `TryRead`. It pairs each view of a later turn with the playback of the turn before it, because a view can arrive before that playback.

  The new-game screen reads the maps' homes and seat limits with `GameMapLoader.ReadSummary` in the core, without loading a map.
- **`AgentWars.Presentation`:** display logic that no rule reads, with no Godot types.
  - `Map` aligns longitudes for a flat map, finds the longitude interval and bounding box of a set of hexes across the 180° meridian, and builds the extent key that tells the camera when to refit. The reference keeps the longitude it draws around in module variables. Here it is a `DrawReference` object that its owner holds, because several clients can share one process. It also holds the terrain colors, the look of each hex, the launch options, and the sample board and battle area of the map proof.
  - `Elevation` reads the elevation packs and samples heights.
  - `Surface` holds the display frame, the laid-out surface, the mesh layout, the drawn ground, picking, the camera's limits and footprint, and the placement of pieces, trees and routes (see Map Rendering).
  - `Board` turns a seat's view into what the map shows: units and piles, marks, last-seen markers, names and the minimap's picture.
  - `Orders`, `Selection` and `Playback` hold the client's order checks and drafts, the gesture and selection rules, and the timeline of a resolved turn with its dice chips. `Playback` also says which waiting views a newer one replaces (`WaitingViews`).
  - `Replay` holds the rules of the replay of a recording: the sequence of steps and holds (`ReplaySequence`), the panel's model, the slider's preview, the frames that a recording turns into, the interface that gives a replay its frames (`IReplayFrameSource`), the builder that makes a frame from the facts of a turn (`ReplayFrameBuilder`, shared by a recording and by the host's replay of the port's own match), the rules of when replay may start (`ReplayAvailability`), the numbering of a client's requests (`ReplayRequestCounter`), and the geometry of the sight lines (`SightMesh`).
  - `Panels`, `Lobby` and `Style` hold the models of the bars, panels, dialogs and the new-game screen, and the shared colors and sizes (`ChromeMetrics`, whose button floor the client's `Chrome/ButtonFloor` applies to every button that enters the scene tree).
  - `Forms` holds the layout model of labels and controls in aligned columns (`FormColumnLayout`), which measures through an interface and never touches a node. The client's `Chrome/Forms/FormColumns` container applies it to every form of labeled rows ([ui-style-guide.md](ui-style-guide.md), Label and Control Columns).
  - `Splash` holds the rules of the startup splash: its subtitle, colors and when it shows (`SplashModel`), the bar's fraction by step and time (`SplashProgress`), the logo's hexagon ring and letters as plain triangles (`HexRingGeometry`, `ChamferedLetters`), and which start skips the loading screen (`StartCurtainRule`).
  - `Diagnostics` holds the rules of the client's log and its failures: the client's facts for the header line (`LogHeader`, which builds the line through Core's `LogHeaders`), the sentences that point to the log (`FailureTexts`) and the count behind the one-time problem notice (`UnexpectedErrors`). It does not log.
- **`AgentWars.Godot`:** the client. `Main` sets up the log, writes the ready line that the load check reads, and opens one of two screens. The match's root also opens a third, the replay of a recording:
  - **The match,** with `Play/GameClient` as its root. It reads the installed maps, shows the new-game and loading screens, loads a map once on a worker (`MatchStarter`, or `LobbyPreview` for the map behind the new-game screen, which hands its loaded map or its running load to the start so that one owner disposes each `ElevationPack`), starts a host in the same process through `MatchSession`, and polls every worker result in `_Process`. Nothing posts to the main thread from a worker. `PlayedMatch` owns the match on screen: its map, chrome, order input, playback queue (which passes over a waiting view that a newer one of the same turn, viewer and phase replaces, by `WaitingViews`) and session, and it frees them when it leaves the tree. It talks to the match only through `IMatchSession`, which three classes implement over the same requests (`SeatRequestSession`): `MatchSession` for a match in this process, `JoinedMatchSession` for a match that another computer hosts, over a `RemoteConnection`, and `HostingMatchSession` for the host player's own client of a hosted game. On a start that opens the title screen, `StartupSplash` covers the window until the maps are read and the title's map behind the screen is drawn or has failed (the preview builds that scene a step a frame, `PreviewBuild` over `FrameSteps` in `Lobby`, so the bar keeps moving), and `SoloStart` starts a match from the new-game screen, under `StartCurtain`'s still picture in place of the loading screen when the global map's preview is already drawn (`StartCurtainRule`, with the splash's own rules in `AgentWars.Presentation/Splash`). Commander controls, keys and the activity log are an optional part (`ICommanderControls`), which a solo match in this process has and the host player's own session has too (`HostedCommanderControls`, over the controls of the match that the hosted game runs now), and a session without them, a guest's, shows read-only commander cards from the host's `commanderStatus` messages. `MatchUpdateReader` hands each update to its part of the screen, and the screen tells the host that a turn's playback is over with `playbackFinished`. `MatchMap` draws a board. `MatchChrome` holds the bars, panels and dialogs of `Chrome/`. `PlaybackRunner` plays each resolved turn before its view shows.
  - **The replay,** with `Replay/RecordingHost` as the root's child. It opens a recording on a worker, shows its loading screen, and makes a `ReplayScreen`, which builds a `MatchMap` and a `MatchChrome` in replay mode and plays the recording through `ReplayPlayer`. A worker reads each turn and builds its frame, and the main thread only draws it. `ReplayPanel`, `ReplaySeekRow` and `ReplayResultPanel` are the interface, and `Terrain/SightLayer` draws the sight lines from the geometry that a worker made. `MeasuredMatch` lets `measure=` time it while it plays.
  - **The replay over a match,** with `Play/LiveReplay` as a child of the match's chrome. P or Playback… turns it on. It asks the host for the strategic turns that have a frame and then for one turn at a time (`HostReplaySource`, with `ReplayRequestCounter` dropping stale answers), builds each frame on a worker with `ReplayStepFrames`, and plays it with the same `ReplayPlayer` and `ReplayPanel` as a recording. `LiveView` draws the live view and puts it back at the leave. While it is on, `PlaybackRunner` holds the queue, and the reader keeps battle updates until the leave. Over a finished match, `FileReplaySource` reads every side from the match file that this process still holds (`MatchFileAccess`), and a guest has none. Inside a battle that the client shows, `LiveReplay` hands P to `Battles/BeatReplay`, which asks the host for the open battle's beats (`HostBeatSource`, with the `replayBeats` and `replayBeat` requests) and draws each past beat on the battle's scene and header through the small set of links the battle screen gives it (`BeatReplayLinks`).
  - **The files,** with `Play/SaveGameFlow` (the system's Save dialog, which copies the file through `MatchFileAccess`, and never over the network) and `Play/LoadGameFlow` (the Load panel, the Open dialog and the seat dialog). `SoloLoadFlow` then frees the running match and starts the load. For the host player of a match between computers it frees the match the same way, and `HostedLobbyOpener` waits until the old match has closed its file (`MatchSession.Closings`) and then opens the saved match in a new lobby. Every `.agentwars` file loads from a copy.
  - **The map proof,** with `MapView` as its root. It draws any map as raised terrain with made-up units and territory, and needs no host.

  Both use `Terrain/`, which holds the terrain, the shader, the camera, the layers for cell looks, unit pieces, marks, lines and trees, and the loader that builds a map or a battle on a worker thread. The terrain shader `terrain.gdshader` draws the coastline, and takes the hex edge, territory border, home dashes and selection ring from the shared `hex_marks.gdshaderinc`. `MapDetails` reads a map's borders, roads, railways and names on a worker. Its `GroundLineLayer` draws the other lines as ribbons on the ground (`ground_line.gdshader`, and `ground_line_under_blocks.gdshader` for roads and railways), which include the same file to lie under those marks, except that national borders lie over the territory border. Roads and railways also lie beneath the city blocks and rubble, which mark the stencil buffer (`hint_city.gdshader`). Its `PlaceNameLayer` draws the names as labels. `MapMeasurement` measures the frame times of either screen through `IMeasuredScreen`, and `MapBusyLoad` runs model calls and saves during a measurement (see Measured Frame Times). `Play/BuildTimeTrial` times a build edit of many hexes in a loaded match for `buildtime=<file>`, with the edits, requests and views it counted.

  The client's log lines start with the local time, and the player's home folder shows as `~` in every line the game writes. The first line of each run names the version, the system, Godot, the renderer and the graphics card, and nothing personal. `ClientDiagnostics` logs an unhandled error and an unobserved task failure, and counts only the engine's and the scripts' own errors, through an engine logger, for a notice. A small notice with Open log folder shows once per run, the first time such an error is counted, and not when a picture or a measurement is made.
- **`tools/`:** `repo_paths.py` names the repository root, the generated pack folder and the default raw data folder (`F:/Data`) for every tool that runs with `python -m`. A script that runs by file name, such as `check_scene.py`, keeps its own root. `generated_packs.py` checks, unpacks and zips the map packs. The five pipelines are `terrain_pipeline`, `weather_pipeline`, `regional_pipeline`, `basemap_pipeline` and `naming_pipeline`, each with its own tests and README, and [terrain-pipeline.md](terrain-pipeline.md) describes what they build. `check_scene.py` is the load check of the Godot client: it runs the client headless, with the user data folders pointed at a scratch folder so that the user's own settings and remembered key are neither read nor changed, and fails on an error line, a nonzero exit code or a missing ready line. `export_client.py` exports the client for Windows, Linux or macOS, copies the packs of the maps you name (or `all` of them) next to the program, copies the notices, `licenses/` and the dedicated host's guide as `DEDICATED-HOST.md` with its sample `dedicated-host.json`, and checks that `licenses/` holds the notices of the exact .NET runtime the export ships. On Windows it then starts the program without a window and has it draw the first of those maps, and for Linux and macOS it checks the exported files without starting them. `export_platforms.py` is the one table of each platform's preset, program, pack, data folders and archive kind, and `export_process.py` runs Godot's export and stops a Godot that stays idle after it has finished. `release_package.py` builds each platform's download from a full export: it checks the folder, and `release_archive.py` writes the Windows zip, the Linux `.tar.gz` and the macOS zip with one `SHA256SUMS.txt`. `clean_machine` checks a download where nothing of the game is installed: the Linux download in a plain Ubuntu container under Docker, and the Windows download on this machine with a scratch profile and no .NET on the path. Each starts the client headless and plays a short match against the dedicated host and a joiner. `history_scan` reads every commit reachable from any ref (the stash excepted), with the commit messages and the annotated tags' messages, and reports keys, private files and personal data by commit, path and kind, never the matched text. It reads the owner's personal patterns from an untracked `.history-scan-personal.txt` and takes reviewed exceptions from `history_scan/allowed.tsv`, each for a kind and a path glob, and optionally only the commits it names. `godot_download.py` downloads Godot and its export templates against pinned SHA-512 sums for the release workflow, `.github/workflows/release.yml`, which pins its actions to full commit ids. `measure_busy_map.py` measures the map while the client makes model calls and saves. `play_matrix.py` plays the host over a matrix of maps and seat counts for [parity-gate.md](parity-gate.md), without a model or a key, and its `figures` mode prints the calls, tokens, costs and outcomes of match files, never a text or a path.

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
- **Order of draws in a turn.** The merge draws nothing. One combat stream runs through missiles, strikes, drops, ranged fire, melee and sieges, each head-on contact has a stream of its own, and production, payroll and hires open theirs after control. Seats are merged in seat order, then Neutral, and explicit rows go in text order of their units, so the order in which a client lists them changes no draw. Boardings are the exception: they draw nothing, but they keep the order sent, because the last free slot goes to the first row.
- **Replay.** `ReplayRandomSources` plays a `RandomDrawLog` back, and fails when the code opens streams or draws in another order than the log. It is built, but no test runs a recorded turn with it. `ReplayedTurnTests` goes the other way: it plays with the seeded generator, remembers the draws, and compares them with the combat and head-on draws in `reference/recordings/combat/` and `reference/combat-rules/`.

**Anti-pattern warning:** This needs a request queue and `async` methods, not an actor framework, a job system or a message bus. If a threading abstraction takes more than a page to explain, it is too big.

### Model Calls as Built

`AgentWars.Core/ModelCalls` holds the OpenRouter client. `OpenRouterClient` is the one type a commander needs: it takes a seat's `SeatModel` (its `ApiKey`, model, reasoning effort and provider sort) and a `ChatRequest`, and returns a completion or a described failure. A model-led seat of a hosted match calls it through `ModelCommander` ([hybrid-ai.md](hybrid-ai.md)), with the key taken from the environment variable `AGENT_WARS_OPENROUTER_KEY`. The tests and the map's load check use the client with a scripted server on a loopback port and a fake key, and no test calls a real model.

- **Failures.** HTTP and network failures come back as text in the result. Only a cancelled call throws, with `OperationCanceledException`.
- **Limits that belong to a key.** The client keeps one `KeyLimits` for each key, so what one key learns never affects a seat with another key. After a reply that says the account has insufficient credits, calls with that key fail at once for 60 seconds (`OutOfCreditsWindow`). A 402 that names an affordable reply size of at least 512 tokens (`MinMaxTokens`) lowers the size for that key, and the call is sent again once. `ForgetLimits` clears both.
- **Time limits.** `ModelCallTimings` holds them, with the reference's values. One attempt may take 180 seconds, body included, and passing that is a timeout. A body that sends nothing for 15 seconds, or takes 180 seconds by itself, is a stall.
- **Retries.** A network error and the statuses 408, 429, 502, 503 and 504 are retried once, after 0.3 to 1 second. A timeout, a stall and a cancellation are not retried, and neither is the model list. The reply is read in pieces as it arrives, and `stream: true` is never sent.
- **One-time resends.** When a model rejects the required tool choice, the prompt cache mark or the response format, the call is sent again without it. When it rejects two user messages in a row, they are joined. `RequestFallbacks` decides and `ChatExchange` sends. `ModelCapabilities` remembers the rejection for that model in this client, along with the last model list.
- **A commander's settings stay out of the protocol.** `CommanderSetup` in `AgentWars.Host/Commanders` holds a seat's key, model, reasoning effort and provider sort, and `ModelShelf` owns the one client that lists the models and keeps the last list. They belong to the host process that the client starts, and no message of the protocol carries them. `AgentWars.Presentation/Commanders` describes the rest of a row (model, effort, sort, doctrine, nickname) as `CommanderChoice`, with the popover's texts, the model and reasoning lists, the copy rules and the text of the last game. No type of that project has a member that can hold a key, and a test walks every type to prove it. In the client, `CommanderKeys` holds each row's key in memory, through `LobbyKeyRows<TKey>` of the presentation, a generic holder that never names the key type and keeps a key that the player typed until the player clears it, and `ModelList` loads the list on a worker. `LocalMatchRequest.Commanders` and `Models` hand them to `LocalMatch`, which builds a `ModelSeat` for each setup that can plan through `SeatLeads`, the method that the console program's `ModelWiring` also uses. A seat without a key or a model is played by the built-in commander. The client's `models=` option names a model server on this machine for tests.
- **Start, Stop and a change of commander go through the loop too.** `CommanderControls` in `AgentWars.Host/Commanders` is what the client's thread calls: `Start`, `Stop`, `Cancel`, `Change` and `Describe` each post one command to `SessionQueue` without blocking, and `CommanderEvents` applies it on the session loop. `CommanderRoster` holds the setup of each AI seat and whether planning is on. A change that comes after a seat's own plan was committed waits in the roster and is applied when the next turn's consultations start. `HostedMatch.SetLead` changes a seat's lead and drops its plan of the turn together, and `HostedMatch.Describe` changes the doctrine and the nickname in the match state. The one event queue lives in `SessionQueue`, which `HostSession` shares with the controls.
- **One commander stops without the others.** `SeatAttempts` in `AgentWars.Host/Sessions` gives each model-led seat an attempt number and a token linked to the session's, and every consultation of a turn begins a new attempt. A `CommanderCancelRequested` event, queued by `HostSession.CancelCommanderAsync`, reaches the session loop like every other change. `AiConsultations` then ends that seat's token and, while its orders run, commits at once the plan of a seat with nothing new (`SeatPlanning.Of`), so its standing orders play. While the round of talks is open the seat leaves the wait, its talk ends with `TalkSilence.Cancelled` even when the call ignores its token, and its plan is committed only when the round has settled, so the turn cannot resolve before the finished talks are stored. A `ConsultationSettled` carries its attempt, and the loop drops one that is not the seat's current attempt, so a late answer changes no orders, memory or notes. A cancel of a seat with nothing running, or after its plan was committed, does nothing, and the session's own token still ends every call.
- **The client reads the commanders' status, cost and activity from one queue.** `CommanderNews` in `AgentWars.Host/Commanders` holds `CommanderNewsItem` values, in the order they were posted: a `CommanderStatus` of one seat (its `CommanderState`, the time it started to plan, the turn and wait of a time-out, its cost, consultation count and thinking time in this match, and its tool counts by group), a line of the activity log, or one of the reference's stop sentences. The client calls `TryRead` from its frame (`MatchCommanders` files the lines in an `ActivityLog` and sums the tool counts in a `ToolGroupsModel`), and `LocalMatch.News` and `CommanderControls` hand it out. At most 10,000 items wait, and when the client does not read, the oldest are dropped and one line says how many. `CommanderStatusBoard` is the only writer, and on a board that no screen reads (a console or dedicated host, `LogsFailures`) it also writes each error line, prefixed with its seat, and each stop sentence to the program's log, so a bad key, no credits or a time-out is not lost: the session loop sets states, and the threads that run consultations add costs and tool uses through a `SeatWatcher`, an `IConsultWatcher` that `ModelCommander` passes to its consultation. Costs come from the usage of every answered call (orders, talks and repairs, also of a consultation that was cancelled or failed), are in memory only and start at zero in a new match, and the tool counts are cleared when the first commander of a round starts. A seat counts as planning from the start of its talk. A stop writes its sentence only when it ended a call. Lines are counts and fixed sentences, and each line is passed through `ApiKey.Redact` at its source, so no prompt, reply, message or key is in an item.
- **A stopped commander leaves the round of talks.** `AiConsultations.TalkUntilCancelledAsync` waits for the talk or for the seat's attempt token, whichever ends first, so a talk call that ignores its token cannot hold the round. Stop and a cancel take the seat out of `_waiting` and the round settles without it, a change of model replaces the seat's lead and keeps it in `_waiting`, and a model or key taken away takes it out. The round's results are stored once, when it closes, and a cancelled talk is `TalkSilence.Cancelled`. See [commander-messages.md](commander-messages.md), The Talk Round.
- **A key stays in memory, or in one encrypted file.** `ApiKey` hides its text from `ToString`, and error texts and returned failure bodies have it replaced with `[API key]`. It is never written to a log, the database, a match file, a recording or a screenshot. The one place it may reach a disk is `KeyFile` in `AgentWars.Host/Keys`: `commander-key.bin` in the client's data folder, apart from the settings file, holding a four-byte mark, a version byte and the bytes that an `IKeyCipher` made. On Windows `WindowsKeyCipher` uses data protection for the current user, so the file is useless on another account or machine. Linux and macOS get `MemoryOnlyCipher` and save nothing. The file is written through `AtomicFile` to a temporary file beside it and then replaces the old one, so the plain key never touches the disk. `RecentGames` (`recent-games.bin`, which holds the tokens of seats) is encrypted and written the same way. A missing, damaged, newer or foreign file loads as no key and logs one line without content, path or exception message. `ApiKey.EncryptWith` and `ApiKey.DecryptWith` hand the key's bytes to a cipher and clear them afterward, and a guardrail test fails when any source but `KeyFile` calls them.

### Storage as Built

`AgentWars.Core/Storage` writes each match to its own SQLite file, with Microsoft.Data.Sqlite. Only `IMatchStore`, `MatchDatabase`, `MatchStateReader`, `MatchStorageException`, `MatchFileProblem`, `MatchFileMessages`, `MatchFileInspector`, `MatchFileHeader`, `MatchFileSeat`, `MatchFileCopy`, `AutosaveFolder` and the recorder's types in `Records` are public.

**When the host writes:**

- **Every hosted match has a file.** `local` and `host` create it before the match starts, in `AgentWars/matches` under the local application data folder, or in the folder of `--matches`. The name holds the UTC time and the match ID, the host logs the path, and nothing deletes old match files. A loaded match goes on in its own file or in a copy ([save-files.md](save-files.md)). A joiner writes none.
- **Each step and each accepted change.** `SessionKeeper` writes the opening state, the state after each resolved turn and each beat, and every accepted change of a person or of the host inside a turn. The runner closes the file after the match ends, fails or is cancelled.
- **Failures.** A match whose file cannot be created does not start. A write that fails later rolls back and is logged, the match plays on, and the next store, flush, copy or close tries it again.

**How it writes:**

- **One writer.** `MatchDatabase` owns the connection on one background loop. `Append` puts a whole step, such as a resolved turn, in an ordered list that drops nothing. `Store` puts a change inside a turn in a single slot, where only the newest waits. Both return at once.
- **Whole state, one transaction.** Each write replaces the rows of every table, so the file always holds one complete state. Only the recorder's `match_records` is added to and never replaced. The map's `hexes` and the fixed `game_config` keys (match ID, scenario and program version) are written once, when the file is created.
- **One program at a time.** The file is locked exclusively while it is open, so read it after the match or from a copy. `SaveCopyAsync` writes what is waiting, then copies through the writer's own connection with SQLite's online backup.

**What the file holds:**

- **The reference's tables.** Only the tables for state that the port already has exist, with the reference's names and columns. `seat_order` goes to six instead of four, and hexes in the details of an order are H3 cell text. State without a column in the reference is in `game_config`.
- **Combat state.** A damaged cell has `is_rubble` in `res_t_feature_overrides`, with only the features it still has. Units aboard are in `unit_transport_assignments`, whose `naval_unit_id` column also names air carriers, as in the reference. The four bonuses and the start month are `game_config` keys.
- **Commander memory.** It lives in `MatchSeat.Memory` and is never part of a `MatchView`.
  - **Tables, with the reference's columns:** notes, callbacks, consultation combat, loss events, turn notes and broadcasts are in `ai_memory`, `ai_callback_subscriptions`, `ai_combat_since_consultation`, `ai_loss_events_since_consultation`, `turn_notes_history` and `commander_propaganda`.
  - **`game_config` keys of the reference (`CommanderConfig`),** written in the port's seat IDs: the campaign, posture, operations, offers, event turns, notes, spared sides, plan picks, consultation turn, new contacts and tool limit mark. `attack_mixes` holds the last attack mix, which the reference keeps in memory only.
  - **What a turn writes.** `StrategicTurn.Resolve` takes the set of led seats. When the turn ends, only those that are still in the match get the loss events, the loss notes (own losses and the others', with who is to blame) and the new contacts. A human seat that no commander leads gets its new contacts too, as in the reference. `TurnResult.Facts` says who fought, lost units and marched, for the rules that decide whether a commander is consulted. The consultation writes the consultation combat rows, not the turn.
- **Battle state.** `BattleConfig` keeps the active battle and what a save during one needs in `game_config`: the reference's keys `ai_only_battles`, `ai_only_beat_limit`, `tactical_battle_snapshot_json_v1`, `tactical_transport_baseline_json_v1`, `tactical_callback_stash_json_v1` and `strategic_previous_hexes_json_v1`, and the port's own `human_battles`, `battle_fought_this_turn` and `battles_this_turn`. The snapshot is `StoredBattle`, written by `BattleJson` with ordinal comparisons on read. The reader refuses a weather that is not spelled exactly as it is written, and a sub-unit whose stored parent is not the parent in its id, with a `MatchStorageException`. The notes of a battle's beats and its broadcasts are in `turn_notes_history` and `commander_propaganda`.
- **Messages, stances and agreements.** `side_messages` holds the sent lines with their seen marks and the drafts that are not yet delivered, `side_stances` and `side_agreements` hold the stances and agreements, and `commander_propaganda` the broadcasts. `relations_history` keeps what each turn held of them, which the match files and the charts will read: the stance of each AI side at the end of each turn, each agreement with its versions, verdicts and attacks, and each AI side's posture and whether its lead activity ran (`MatchState.Relations`, in `AgentWars.Core/Relations`, beside the diplomacy so that nothing an AI side reads comes across it). `HostedMatch` records it whenever the state changes an agreement, and after each resolved turn (`RelationsRecorder`). It also records the side statistics at the match start and after each resolution (`TurnRecords`, `StatisticsRecorder`, see [match-statistics.md](match-statistics.md)). `statistics_history` keeps every side's numbers turn by turn (units, hexes, production, credits, upkeep, losses, model cost) and the hexes that sides took from each other (`MatchState.Statistics`, in `AgentWars.Core/Statistics`, beside the relations history). Version 6 added this table. `game_config` holds the eight options and the limit notes.
- **What a load needs.** Version 8 added `seats.side_code` (the stored code, which no longer follows from the seat's kind), the model settings, tally and former player of a seat, the tactical rows of `turn_notes_history` and `commander_propaganda` (a beat's strategy, note and broadcast), the destroyed parents in the stored battle, and the `chosen_battles`, `sight_cues` and `sight_cue_seen_units` settings.
- **Several humans.** Version 9 adds the options of a match with several people and the marks of a stand-in seat. The `game_config` keys `turn_timer_minutes`, `player_drops`, `pause_on_disconnect` and `knocked_out_see` (`HumanOptionsConfig`) and `human_beat_limit` (`BattleConfig`) hold the options, and a key that is missing reads as its default: no timer, standing orders, any match, the fallen side's own view, and 50 beats. A value that is not an option refuses the file. The columns `seats.stand_in`, `side_messages.from_stand_in` and `side_messages.to_stand_in` default to 0. A recorded frame names its columns, so one written before `stand_in` restores with the mark off, and any other difference in a frame's columns is refused (`StateFrames`).
- **The unfinished turn.** While the AI sides plan, the file holds the turn's opening state (the planning base of `SessionKeeper`, in `AgentWars.Host/Saving`) with every change of a person or of the host applied to it, and never the live state with the AI sides' half-made plans. In a turn that opened with a battle, the file holds the same base, with the battle in it and the key `turn_plans` with an empty list, until every asked seat has answered, also after a player left that battle. Then the live state is written with the plans, so a load keeps them ([save-files.md](save-files.md), Plans of a Turn That Opens With a Battle). Any other battle writes the live state. A later load starts the turn again with its talks. The file holds neither the host seat nor what each client has received ([commander-messages.md](commander-messages.md), The Match File).
- **Step losses.** Version 10 adds `steps_lost` to `units` and the `game_config` key `step_losses_enabled`, which reads as off when it is missing. Version 12 adds `stepsLost` to each sub-unit of the stored battle, which reads as 0 when it is missing.
- **Its own format.** The `application_id` is `AWGD` and the `user_version` is 10 (`MatchFileSettings`). The read-only reader refuses any other version, and a load upgrades version 8 or 9 first (`MatchFileUpgrade`, see [save-files.md](save-files.md)), so the port and the reference cannot open each other's files. The replay of Electron recordings uses a separate reader, `Recordings` in `AgentWars.Core`, and only shows them. Raise the version when a table or a stored value changes. The keys `turn_plans` and `consult_basis` came within version 8, and the upgrade leaves them as they are ([save-files.md](save-files.md)). Enums are stored as fixed text (`StoredText` and `StoredCombatText`), never as numbers.
- **Reading.** `MatchTables.ReadAll` rebuilds the `MatchState` from a file of the same version and map, for `MatchDatabase.OpenAsync` in a load and for `MatchStateReader` in tests. When a crash stopped a write, SQLite first undoes it from the journal beside the file, so keep the two together. The host opens a match with `SavedMatch.OpenAsync`, and the client plays it on through `LocalMatch.LoadAsync` ([save-files.md](save-files.md)).
- **The recorder and the automatic saves.** `match_records` is an append-only table of frames and events that `MatchTables.Replace` never clears. Its steps go through `IMatchStore.Append`, and the session waits while more than four of them are unwritten. The `autosaves` folder keeps the newest five copies that the client's matches made. [save-files.md](save-files.md) describes both.
- **Opening a saved match.** `MatchFileInspector.Inspect` reads a file's header (map, turn, whether it ended, and each seat) without a map and without writing to it. `MatchFileCopy.PrepareAsync` gives the path to open: a file directly in the matches folder is opened where it is, and any other file is copied there first, with its journal, checked, and given a new name and a new match ID, so an original is never opened for writing. `MatchDatabase.OpenAsync` then takes the file's exclusive lock and reads the state through the same connection. A file that cannot be opened throws a `MatchStorageException` whose `Problem` (missing, not a match file, other version, no match, unknown map, in use, damaged) has one sentence in `MatchFileMessages`. Neither the sentences nor the exceptions and log lines of this code hold a path that was given. A failure of the disk gives a `MatchStorageException` with no `Problem`.

**Adding state to a match:** a new member of `MatchState`, or of a type it holds, needs three things.

1. A column or table, as a class in `Storage/Tables` with one line in `MatchTables.All`, or a group of `game_config` keys with one line in `ConfigGroups.All`.
2. Different values in the samples of `StoredStates`.
3. A higher `user_version`.

`StoredStateCoverageTests` names a member that has the same value in every sample, and a member that does not survive a write and a read.

---

## Host, Clients and the Protocol

### Sessions and Seats

A match is a **host session** with a seat list of two sides up to the map's maximum: six on the global map and three to six on a regional map, where the reference never allows more than four ([multiplayer-v1.md](multiplayer-v1.md), How Many Sides). Each seat has a kind (human or AI), a side, a nickname, and for an AI seat its commander settings: model, key, reasoning, provider and doctrine. A human seat may be **claimed** by one connected client or be **vacant**. An AI seat is driven by the host's commander pool.

**As built,** a seat has a neutral ID (`seat1` to `seat6`), a kind and a nickname. The ceiling of six, `SeatList.MaxSeats`, is shared by every map, and each map's own maximum is `MapProfile.MaxSides`, checked when a match is created. The ID never says whether the seat is human or AI.

A match's seat (`MatchSeat`) also has a side code, a home region, a doctrine for an AI seat and its knockout state, and keeps the order that the host gives. Side codes are `h1` to `h6` for humans and `a1` to `a6` for AIs, each numbered in seat order when the match starts. A seat keeps its code when it changes hands, so an AI seat can have an `h` code ([save-files.md](save-files.md)).

### The Host Session as Built

Built today, in `AgentWars.Host/Sessions`:

- **One event queue.** `HostSession.RunAsync` is the only code that touches the match. It reads one bounded queue of events (client attached, request received, client dropped, consultation settled) and handles them one at a time, so nothing needs a lock.
- **One reader and one writer for each client.** The reader posts requests, then a drop event when the connection ends. The writer sends from a bounded queue of 256 messages. A client whose queue fills is cut off, so a slow client cannot stall the loop. A message that comes after a goodbye, a flush or the disposal has closed the queue, such as a heartbeat's ping, is dropped, so the messages already queued still go out. A lobby or a match that closes starts a connection whose attach its loop never read, so that connection gets its goodbye too. A connection that reaches a hosted game after it closed, or that waited for a stage when the close came, is sent the game's goodbye within two seconds before it is closed. A view or a lobby state that has not been sent yet is replaced by a newer one instead of taking another place in the queue (`SnapshotSlots`), unless the start of a match or a snapshot of another kind came between, so requests from one client cannot get another client cut off. Any failure in one connection drops that client only. A connection that the host cuts off or disposes on purpose logs its stopped reader and writer at debug level, and any other failure is logged as an error.
- **The match.** `HostedMatch` owns the map, the `MatchState` and the random sources, and is the only class that changes the state. It applies edits (a person's patrol has at most 64 waypoints and a build queue at most 100 entries, `EditLimits`), checks orders (`FindOrderProblem` for a human's whole Ready, `ApplyAiPlan` for an AI's rows one by one, both through `OrderRules`), resolves each turn with `StrategicTurn`, and ends the match at the turn limit with `TurnLifecycle.EndByHost`. `HostSession` keeps connections, seats and the orders that each seat committed. A seat's kind comes from the seat list and never from the state. A match opens from a `MatchOpening`: its seats, its `MatchSettings` and its seed. `HostedMatch.Create` checks the settings first (size, victory rule and turn limit, the four bonus levels and the starting month from 1 to 12), and refuses a bad one with an `ArgumentException` that names the option and never its value. `LocalMatchRequest.Settings` carries the choice, and null keeps `MatchOpening.DefaultSettings`, which is what every hosted match had before, so the opening state and the random numbers are unchanged. A match that starts from a lobby gets the lobby's options instead (`LobbySettings.Setup`, `MatchBuilder`; [multiplayer-v1.md](multiplayer-v1.md), Plans and Ready).
- **The commander pool.** `AiConsultations` starts one consultation for each AI seat that is still in the match, against a deadline in `AgentWars.Core`, off the loop, and each posts its plan as an event. For a scripted commander, a timeout or a failure counts as an empty plan, and the host drops the bad edits and orders of a plan one by one and logs each without private data.
- **Seats that a model leads.** They go through a second seam, `IModelCommander`. The host decides on the live state whether the seat is consulted at all (`ConsultOpening`), makes a `ConsultWorkspace` for it, and `CommanderPool.ConsultModelAsync` runs the commander against a deadline of 675 seconds. The result is a `ModelPlan`: the orders of the final reply, or none, and the seat's own part of the workspace (`SeatPlanning`). The host puts that part into the live state, where humans have edited meanwhile, and changes nothing that another seat owns. The orders of a led seat are gathered when the turn resolves (`TurnOrders`). What each outcome leaves behind is in [hybrid-ai.md](hybrid-ai.md), What Comes Back.
- **The round of talks.** At the start of a turn the host first decides, for every led seat, whether its policy calls for a consultation (`ConsultOpening.Evaluate`), and stores what that changed. Then the seats whose policy said yes, and whose `ConsultSettings.Messages` is on, talk together (`TalkRounds`, which runs `TalkRound` off the loop) unless the message mode is off or no seat speaks. The round posts one `TalkRoundSettled` event, unless the host stops first, and the loop stores the results (`TalkResults`) under the options in force then, and sends every client a new view. Only after that does each led seat get its workspace from the live state (`ConsultOpening.Begin`), and a seat that its policy left alone is consulted anyway when a message reached it and its `ConsultSettings.Messages` is on. Its orders deadline is the 675 seconds minus the time the round took. A seat counts as busy until its consultation settles, so a turn cannot resolve during a round. A stop cancels the round and awaits it with the consultations. `SessionOptions.Time` is the clock of the round and of the waits at the end of a match, so a test moves it by hand.
- **Battles.** `BattleRunner` (in `Sessions/Battles`) holds what a battle needs between events: the offers after the strategic ranged phase, the humans' answers one at a time in seat order, the queue of chosen hexes, the parties' committed beats, and the beat's playback. The battle's state is in `MatchState.Battle`, so the match file keeps it, and the notes of its beats, the queue of chosen hexes and the sub-units' destroyed parents are stored with it. The open offers, the committed beats and the last beat's playback are not stored, so the first update after a load carries no playback.
  - **The turn.** A turn that has contested hexes pauses in `StrategicTurn.ResolveToMelee` until the offers are answered, then `Finish` plays melee. A turn with no offer goes on at once through `Continue`, so its draw log holds one combat stream, as in the reference. While offers are open, `HostedMatch.ViewFor` widens the offered seat's view by its offered hexes (`BattleOffers.Widen`).
  - **The turn's plans.** A battle that is offered when the turn starts opens first. `TurnOpening` then holds the turn's consultations beside it, and `PlayBattle` starts no talk, consultation or beat while `WaitsForTurnPlans` is true (an AI seat that was asked has not answered). `PlanningOpened` runs once for each opening of planning and asks every active AI seat that has no commitment and is not pending.
  - **Planning.** A human may also start a battle during planning (`PlanningEntry`), which withdraws every AI commitment until the last battle has ended. While a battle runs, other seats' edits and Ready are refused with `BattleInProgress`, and a seat that is not a party shows as waiting.
  - **Beats.** Every human party's orders are checked when they are committed (`BeatChecks`), and a model-led party is consulted by `BattleConsultations` after talk in `BattleTalkSettled`. The talks and calls of a battle share a token linked to the session's, and a battle that ends before its beat resolves, such as when a player leaves it, cancels the calls that are still out (`BattleConsultations.EndCalls`), so a seat never has a beat call beside its next call. Only the answer of the call that the status board shows for a seat settles it there. A refused beat changes nothing, neither the match, the battle nor the host's random draws, both when it resolves (every refusal comes before a random stream is opened) and when the commit check refuses it. A beat is refused only for a reason that no dice decide: a boarding that the beat's fire or marches make impossible is dropped, and the beat is played. A refused beat takes back the orders of the party that refused it.
  - **Dropped parties.** A vacant human party misses its beats with empty orders while another human party holds its seat. While no human party holds its seat (`SeatClaims.BattleWaitsForReturn`), `TurnCycle` plays no beat, so the loop reads its queue and writes no match file until a player reclaims the seat, and every `seatView` and `observerView` sets `battlePaused`. A client that holds a seat or observes during a battle gets the battle at once, so a player who comes back sees the beat to commit.
  - **The client's side.** The Godot client rebuilds the battle from the view (`BattlePlanning` in `AgentWars.Presentation`) so that the rules check orders before they are sent, and the host still validates every request. A beat refused as it resolves sends the human a refusal, which shows as a toast. A client holds a battle until the turn that led to it has played, answers the host's offer through the Tactical Battles list or sends a start request from a marker, and presses Ready for the player after a battle that the player fought, once the AI sides have planned ([ux/modes-and-transitions.md](ux/modes-and-transitions.md)). These are the client's decisions, and the host holds no state of them.
  - **The default setting.** The defaults of `BattleSettings`, `MatchSettings` and the console stay off, because a console run has no player to answer an offer. The Godot client asks for `HumanBattles.HumanAgainstAi` in a match with a human seat, and for no AI-only battle there (`LobbyOptions.ToMatchSettings`).
  - **Five facts the client needs.** A battle's end notice lists the strategic units that it destroyed, for viewers who may see them (`BattleNotice.Destroyed`). A beat refused as it resolves is answered with `InvalidOrders` and its text. A seat's own view says whether it has fought this turn (`OwnView.FoughtThisTurn`). The offer carries the seat's own units in each hex (`Yours`) and the hexes that cannot be fought (`WorldMapOnly`). A message line says whether it was written in a battle (`MessageLine.InBattle`), with neither the battle's id nor the beat.
- **Edits.** An edit changes the state at once, through `SeatEdits`, and is answered to its own seat only. Only a dismissal can change what other seats may see, so only it sends every seat a new view. An edit is refused while the seat is Ready, for an old turn, and from a seat that is out.
- **The host decides the seat.** Only the claim request names a seat. Every other request is for the seat the connection holds.
- **Waiting rules.** The first turn waits until every human seat has been claimed once. After that a turn resolves when every seat has committed, is a vacant human seat, or is knocked out. When players have dropped, `MatchPause` decides whether the match waits ([multiplayer-v1.md](multiplayer-v1.md), When a Player Drops), and a battle with a human party waits for one to come back (Battles, above).
- **Observers.** An `observe` request makes a client an observer, which the host allows only while no human seat is playing, or from a knocked-out human when the match option Knocked-out players see is Every side. An observer gets `observerView` messages in place of `seatView` ones, built by `MatchViewProjection` for one seat or by `AllSidesView` for every side. Its `viewAs` is null for every side, and nothing may read the view's own seat then. A turn resolves after every observer asked for it with Ready, when no human is playing and a session was made to wait for an observer. `Observers`, `ObserverRequests` and `SessionBroadcast` in `AgentWars.Host/Sessions` hold the observers, answer their requests and decide who gets which message.
- **Resolution order.** The turn resolves seats in the order of the match's seat list, not arrival order, so the same seed and orders give the same result.
- **The end of a match.** After the last turn or an earlier result, each seated client gets its final view. The host then waits up to 30 seconds for each client's last messages to go out, and up to two seconds more for the client to close, before it closes the connection itself. A cancelled match does not wait.

### Hosting a Game as Built

A game that others can join goes from a lobby to a match and back. The rules are in [multiplayer-v1.md](multiplayer-v1.md), The Lobby. This section says which class does what.

**The lobby is its own loop.** `LobbySession` in `AgentWars.Host/Lobby` owns a `SessionQueue` of its own and reuses `ClientConnection` and the session events, so a client attaches to it as it does to a match. It touches the player register for seats and tokens, and nothing of a match.

- `LobbyTable` holds the seats and checks each change, and `LobbyChat` keeps and limits the chat.
- `LobbyStartCheck` decides whether the match may start and builds the start (`LobbyStart`), whose seat numbers differ from the lobby's when empty seats were left out.
- `LobbyContents` makes the content of a saved match's lobby.
- The client's wording of what the lobby waits for is `LobbyWaiting` in `AgentWars.Presentation/Lobby`, which has its own input type because Presentation does not reference the host.

**One object hosts a game.** `HostedGame` in `AgentWars.Host/Hosting` hosts it from the open door to the last goodbye. It owns the door (`HostedDoor`: the listener and the certificate of the run, kept to the end so that a returning player sees the same fingerprint, and `DoorKeeper`, which remembers the last opening and answers the lobby's requests to open and close it), the gate, the register and the stages.

- **The stages** are `LobbySession`, `HostSession` and `MatchOverRoom`, and each implements `IClientSink`. `HostedGame` routes a new connection to the current one through a task that is pending while the stage changes. The gate's `RequiredMapId` and `RefusesAll` change with the stage.
- **Moving a connection.** A `ClientConnection` posts through a `ConnectionRoute`, so it can move from one session's queue to another's. The new queue gets `ClientAttached` first and the route moves after it, so a drop can never come before its attach. A drop that a closed queue refused is posted again to the new one, and a connection that a closing stage refuses is offered to the next.
- **The start** (`StartMatchAsync`). `MatchBuilder` makes the map, `MatchDatabase` and `HostSession` before anything moves, from the lobby's `LobbyStart` and a `HostedMatchPlan`. `LobbySession.Seal` closes the lobby's queue when the build has worked, and `Reopen` takes the lobby back when it has not. `PlayerRegister.RemapSeats` then renumbers the seats from the lobby's `Original` to the match's `Number`, and `matchStarting` tells each client.
- **The end.** A session that ends by its own rules calls `SessionOptions.Handback` instead of saying goodbye, after `WaitSentAsync` has put each client's last messages on the wire. `MatchOverRoom` then holds the connections: it answers pings, notes drops and refuses every request with `matchOver`. `HostedRun` owns the session's task and its match file.
- **The next lobby.** `ReturnToLobbyAsync` closes the match file, clears every seat but keeps every token, and gathers the same connections in a lobby. `NewMatchAsync` also keeps the players' seats: it builds the lobby from the checked start of the match that ended (`NextLobby`).
- **Closing.** `CloseAsync` says goodbye in every state. It stops the listener first, then the session, and closes the match file last. A connection that signed in a moment before, and that no stage has taken yet, is sent the same goodbye by the closed stage (`ClosedSink`, `LateGoodbye`) before it is closed.

**The public entry.** The members of `HostedGame` that concern the lobby take internal types, so the client opens one through `HostedLobbies`: `BeginNew` with a `NewLobbyRequest`, or `BeginLoaded` with an opened saved match. The request carries the commanders' keys and the stand-in's set-up as host-side values only, and no message of the lobby holds one (`HostedLobbiesTests`). `DedicatedHost` runs a `HostedGame` with no local player.

**On the client,** the match screen reads the lobby that arrives after the end and hands its session back without closing it. A guest who was away and comes back after the next match has started gets that match's views instead. The screen of a joined match hands the session back at the first view of another map, of an earlier turn, or any plain view after its own end, with that view first and every later update behind it, and `JoinFlow` loads the map and shows the new match.

### The Protocol

Clients and the host exchange a small set of messages. The reference has 79 IPC channels (`src/shared/ipc/channels.ts`): 76 requests from its screen and 3 messages pushed from its main process (two deferred consultation results and the OpenRouter log). That list is the starting inventory for the protocol, regrouped by purpose rather than ported one to one. The reference's screen mostly pulls state; the port's host pushes each seat's view.

| Direction | Message kinds |
|---|---|
| Client to host | Join and claim seat, new-game and option changes (host seat only), order edits, Ready and un-Ready, battle beat commits and exit, messages to other seats, save (host seat only, and the file stays on the host), commander settings (host seat only, and only in-process, so no key crosses a socket), replay requests (the timeline of turns and beats with `replayTimeline`, one step of it with `replayStep`, and the older `replayTurns`, `replayBeats` and `replayBeat`) and chart requests |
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
| Host to client, before sign-in | `greeting` | The protocol number (`SignInProtocol.Number`, 7 since the replay messages carry one timeline of turns and beats, after 6 for a replay step of every side carrying every seat's report and battle views carrying the steps that sub-units have lost, 5 for service records in views and births, 4 for step losses, 3 for the `editBatch` message and 2 for the `hostFailed` goodbye, the replay messages and the beat replay messages (`replayBeats`, `replayBeat`), and raised whenever a message changes shape or a message or a goodbye reason is added), the game version, whether a password is needed, the host's nonce, the salt of the password's key and the ID of this run. Says nothing about the match |
| Client to host, before sign-in | `signIn` | The two versions, a name, the client's nonce, the IDs of its installed maps (at most 64 are read), and either a proof of the password or a player ID with a proof of the token. A password or a token is never sent |
| Host to client, before sign-in | `welcome` | The player's ID, the host's own proof (when the client sent one), and whether the host is in a lobby or a match |
| Host to client, before sign-in | `refused` | A reason (too many connections, another version, wrong password, no password needed, too many tries, a missing map, full, every seat is taken, the seat is not kept, the match is over, not a sign-in), the host's versions, and the map's ID for a missing map. The host closes the connection after it |
| Client to host | `claimSeat` | The seat to claim |
| Client to host | `edit` | The turn number and one edit: a standing order, a build queue, a hire, a dismissal or a cargo slot, each with its own `kind` |
| Client to host | `editBatch` | The turn number and 1 to 4096 build queue (`setQueue`) and Keep building (`keepBuilding`) edits, which the multi-hex build popup sends as one request, as do the scripted players for their edits of these kinds (`EditRequests.Group`). The client splits a longer run into several |
| Client to host | `ready` | The turn number and the seat's explicit orders for it: boardings, moves, ranged attacks, air strikes, ferries, air drops and missile launches |
| Client to host | `unready` | The turn number |
| Client to host | `stageMessage` | The turn number, the recipient (a seat, or null for Public) and the text. The field `to` must be there, so a forgotten recipient is never Public |
| Client to host | `cancelMessage` | The turn number and the recipient of the draft, or null for Public |
| Client to host | `changeRules` | The victory rule, the turn limit and the four bonus levels (`MatchBonusLevels`, without the starting month). The same right as `changeOptions`. A limit before the current turn, a limit that is not one of 20, 30, 40, 50 and 100, a missing limit under the limit rule, and a level that no name stands for are rejected as `invalidOptions`. Deathmatch drops the limit. `RuleRequests` answers it and `RuleOptionChange` in `AgentWars.Core/Outcomes` changes the state, keeping the starting month |
| Client to host | `changeOptions` | Whether AI commanders talk to each other, and the allowance for each of the five kinds of agreement, and optionally the AI-only battle mode, the beat limit as text (a number or `unlimited`), the mode of battles with humans, Sight cues and the options for several humans: `turnTimer`, `playerDrops`, `pauseOnDisconnect` and `humanBeatLimit`. One that is not named stays as it is, and a value that is not offered refuses the whole request (`BattleOptionChange`, `SightCueOptionChange`). Settings' Match tab sends all four battle fields together whenever it sends the request. Only the client that holds the host seat may send it, whatever the seat's phase, also while it observes. The codec refuses a line with a missing or unknown value |
| Client to host | `observe` | The seat to watch as, or none for every side |
| Client to host | `handSeatToAi` | A human seat that nobody has claimed since the match was loaded, to go to an AI commander ([save-files.md](save-files.md), Handing Over a Seat and Giving It Back). Only the player in control may send it, so it also works on a dedicated host, and only while the loaded match waits for a human seat. Any other case is rejected as `seatCannotBeHandedOver`. The Players tab sends it from its Give to AI button, shown on the rows that the `players` message flags |
| Client to host | `releaseSeat` | A seat whose player is away, to be opened to anyone. Only the player in control may send it, and it names a seat and never a player. Rejected as `notHostSeat`, `noSuchPlayer` or `playerConnected` |
| Client to host | `removePlayer` | A seat whose player, connected or away, is removed: the seat opens, the token ends and a connection is closed. Rejected as `notHostSeat`, `noSuchPlayer` or `hostSeatKept` |
| Client to host | `leave` | No fields. The player leaves on purpose: the host handles it as a drop of that connection at once, with no wait for the heartbeat, and the seat and the token are kept |
| Client to host | `playbackFinished`, `timedReady`, `timedBeatReady` | The clocks (below). `playbackFinished` carries the turn that is open for planning and is ignored without a timer or a seat. `timedReady` and `timedBeatReady` answer a `sendNow` with the draft orders of a turn or of a beat, and are rejected as stale when nobody asked |
| Client to host | `answerDrop`, `waitForPlayer` | `answerDrop`: a seat and `wait`, `standingOrders` or `standIn`. `waitForPlayer`: a seat and on or off. Only the person in control sends them, and on a dedicated host any seated player after two minutes for `answerDrop` |
| Client to host | `replayTimeline`, `replayStep` | The replay of the match in progress. Each carries a request number that the client counts up. `replayTimeline` asks for the steps of the match, turns and battle beats, that the client may see, and `replayStep` for one of them (a turn, or a battle and a beat). The list is sent as runs (`TimelineRun`), and a history over 10,000 runs or 100,000 steps is refused with "This match's history is too long to replay." and never cut. A step that is not in the client's list is refused with "This step is not in your side's history.", whether it is hidden or unknown. The older `replayTurns` asks for the strategic turns that have a frame. The host reads the open match file through the writer's own connection and projects the turn for the client's seat with fog, or for every side for an observer. The answer is always `replayTimeline`, `replayTurns` or `replayStep` of host to client with the same request number, with `failed` when the read failed and a `refusal` sentence when the host refused (no seat, a read already in flight for this client, or a match that is over), and never a bare `rejected`. A `replayStep` holds the view, the view before it and the playback of the turn before, the births, whether Play runs that turn on this step (`playsTurn`), for a beat the battle's board and what led to it (`battle`), the last beat of a battle that ended just before (`battleEnd`), and, for an observer only, every seat's report of the turn and, on the step that plays the turn, the sight lines. An answer that is too large loses the reports first, then `battleEnd`, then a beat's view before, playback, sight lines and `playsTurn`. Saving a copy is not a message: the player whose computer hosts the match saves through `MatchFileAccess` in the same process, and no message carries a path |
| Client to host | `replayBeats`, `replayBeat` | The replay of the beats of the open battle, with a request number as above. `replayBeats` names the battle and asks for the beats that have a frame, and `replayBeat` for one of them. The host serves only the battle that is open and that the client's seat or observer view may see, cut with the battle's own sight rule (`BattleViews`), and refuses any other with "The battle is over, so the replay was closed.". The answer is always `replayBeats` or `replayBeat` of host to client with the same request number, with `failed` or a `refusal` sentence as above. A beat that the seat did not see is refused with "This beat was out of your side's sight.". A `replayBeat` holds the battle view, the view before it and the playback of the beat that led to it. An empty list with neither `failed` nor a refusal means that the battle has no recorded beat yet |
| Host to client | `matchPause` | Whether the match is paused, why (`waitingForSeats` or `nobodyConnected`), the seats waited for, whether a question is open, since when, whether this client may answer, and whether this is the first return after a pause with nobody in it. Only to seated clients, and never in a match that nobody dropped out of |
| Host to client | `clock`, `sendNow`, `ordersDropped` | `clock`: which clock (`clock` field: turn, beat or offer), total and remaining milliseconds, whether it runs, and a total of zero for a clock that ended. `sendNow`: the clock that ran out and its turn or beat number. `ordersDropped`: what the host dropped from a draft, one sentence each |
| Client to host | `lobbyTakeSeat`, `lobbyLeaveSeat`, `lobbyHome`, `lobbyName`, `lobbyChat` | What every player in a lobby may do: take an open human seat, leave it, pick its home, change the own name and write a chat line |
| Client to host | `lobbyMap`, `lobbySeatKind`, `lobbyCommander`, `lobbyOptions`, `lobbyOpen` | What only the host player may do: change the map, a seat's kind, an AI seat's commander name and model (never a key), the match options (with the game options of the solo screen in `setup`), and open or close the door. A change that costs a player their seat needs `confirmed`, and the refusal `needsConfirmation` names who would lose one |
| Client to host | `lobbyStart` | Starts the match. Only the person in control may send it. `confirmed` accepts empty seats on a dedicated host |
| Host to client | `lobbyState` | The whole lobby: the map, the seats, the options, what the start waits for (`startWaits`: `seatEmpty`, `playerAway`, `needsHome`, `needsTwoSides`), and this client's own seat and rights |
| Host to client | `lobbyChat` | New lines of the lobby's chat. A player who arrives gets the last 100 |
| Host to client | `matchStarting` | The map and the client's own seat, when the lobby's match begins |
| Host to client | `players` | The human seats: each player's name, whether they are connected or away, whether a stand-in plays the seat, the round trip, whether the player in control could hand the seat to an AI commander now (`canHandToAi`, absent from an older host and read as false), and for an away seat how long ago the player dropped (`awayMilliseconds`, elapsed time, absent from an older host) |
| Host to client | `commanderStatus` | Each AI commander's model, state, consultations, planning time and cost, and a stand-in's, with optional flags for a seat that names a model that is not running (`noModel`) and a party with no unit left in its battle (`noUnitsInBattle`), and how long ago the seat's last consultation finished (`lastConsultAgoMilliseconds`, elapsed time, absent from an older host), to every client that holds a seat or observes, at most twice a second. Never a key, a prompt or a reply |
| Client to host | `ping`, `pong` | A sequence number. The heartbeat of a connection over a network (below). The host answers a `ping` from its read loop and never posts either to the session |
| Host to client | `relations` | The agreements (with terms, intent, reasons and decisions), stances (without their reasons) and postures of every AI commander, a stand-in's only once the match has ended or to its returned player (`StandInPrivacy`), turn by turn, in parts of at most 200 records, to every client that holds a seat or observes. `RelationsFeed` sends the whole history first and then what changed. A part is about 110 KB of plain text and under 430 KB at the worst, against the 1 MB of a socket line (`MessageSizeTests`). Never part of a view |
| Host to client | `seatToken` | The seat and the 32-byte token that lets its player take it back, sent once to the client that took the seat, and only to one that signed in. Its text leaves the token out. Never part of a view |
| Host to client | `goodbye` | The last message of a connection that the host ends on purpose, with a reason: `hostLeft`, `matchOver`, `removed`, `replaced`, `hostStopped`, `noSeat` or `hostFailed`. The client reads it, and the host closes after it |
| Host to client | `ping`, `pong` | A sequence number, as the client's pair. The client answers a `ping` from its read loop, and keeps the round trip of the last pair |
| Host to client | `statistics` | Each side's numbers (units, hexes, production, credits, upkeep, losses, model cost) and the hexes that sides took from each other, turn by turn, in parts of at most 200 records, to every client that holds a seat or observes. `StatisticsFeed` sends the whole history first and then what changed, after `RelationsFeed`, and filters it for each client with `StatisticsVisibility`: another human's side and its captures are left out until the match ends, an observer gets every side except one that a stand-in plays, and a change of seat, of observing or the end of the match sends a whole history again (`restart`). Never part of a view |
| Host to client | `commanderWords` | The broadcasts and strategy notes of every AI commander, for each turn and each beat of a battle (a stand-in's notes wait as in `relations`), in parts of at most 100 lines and 250,000 characters, to every client that holds a seat or observes. `WordsFeed` sends them after the messages. Never part of a view |
| Host to client | `seatView` | The seat's `MatchView`, the public status of every seat, and `battlePaused` while a battle waits for a human party to reclaim its seat |
| Host to client | `observerView` | An observer's `MatchView`, the seat it belongs to (none for every side), the public status of every seat, and `battlePaused` as in `seatView` |
| Host to client | `rejected` | A reason and one sentence of detail |
| Client to host | `startBattle` | A contested hex that the seat sees, to fight at once during planning |
| Client to host | `battleChoice` | The turn and the offered hex to fight, or none to let it go |
| Client to host | `offerBattles` | Whether the seat is offered tactical battles at all. The client sends its game menu's tick when a played seat's first view is shown, at each change, and once more after the next view that follows a change. It also answers an offer with Ignore at once while the tick is off |
| Client to host | `beatReady`, `beatUnready` | The beat number and the party's `BeatOrders` (moves, ranged fire, strikes, drops, ferries, boardings), or the take-back. A bad row of any human party refuses the whole request |
| Client to host | `battleCargoSlot` | A slot edit of a carrier in the battle, which takes effect at once, and its view goes to every client with a role |
| Client to host | `exitBattle` | Leaves the battle with the voluntary exit mapping |
| Host to client | `battleOffer` | The hexes offered to the seat, with who it would fight and the seat's own units there (`Yours`), while offers are open. `WorldMapOnly` lists the contested hexes the seat sees that cannot be fought and resolve on the world map: three or more sides, two other sides, and the seat's own hex whose battle could not be placed |
| Host to client | `battle` | A party's or watcher's view of the battle, with the last beat's playback, or the notice of its end. A watcher that sees the hex but does not fight gets both cut to its own fog (`BattleWatch`). A seat that does not see the hex gets one notice with the sides and the battle's continents at the start, when the parties change or when it stops seeing the hex, and one at the end, and nothing for each beat. When a seat is handed to an AI commander during its battle, a client that sees the hex gets the view again in the same beat, with the new parties and no playback. A client that first holds a seat or observes during a battle gets it at once. The ending update carries the last beat's playback, the end reason and, for an elimination, the winner only when the battle ended with that beat, which means that its playback was not sent yet, and only to a viewer who sees the hex. The ending update also carries `Final`, the battle as it stands after that last beat (its units, rubble, airports and fortifications), cut to the viewer's fog like any watcher's view. A battle that was left, or that the host ended with no new beat, gives none of the four, so no playback reaches a client twice. A null reason means that the battle ended without a beat, or that the viewer does not see the hex. The ending notice also lists the strategic units the battle destroyed (`Destroyed`): every one for a viewer that sees the hex, and only its own for any other. A battle that was left at once lists them too. After a beat that the rules refuse as it resolves, the party whose orders were taken back gets a `requestRejected` with the rules' text, after the views |
| Host to client | `messages` | The messages the client may read, in parts of at most 200 lines (`isRestart` marks the first part of a whole history), each with its sender, recipient (null for Public), text and turn. A client with no seat that does not observe is sent none |
| Host to client | `turnPlayed` | What the seat may watch of the turn that just resolved: launches, flights, shots, moves, losses by stage, and the dice, as `TurnPlayback`. Its own moves and flights, and those of an observer of every side, also name the cargo. Queued before the new `seatView` or the `matchEnded`, once for each resolved turn. The `seatView` can still arrive first, when it takes the place of an older one that was not sent yet, so a client pairs the two by turn number. Its `LostHexes` hold the hexes that the seat lost to a named controller with no unit of its own left on them, which the melee stage marks, and an observer of every side gets the union over sides. Its `Sights` hold the sight cue lines, for an observer only: those of every AI side, or of the seat it views as, and none while a human still plays. The message itself is not stored, but the recorder writes the turn's playback ([save-files.md](save-files.md)) |
| Host to client | `matchEnded` | The seat's final `MatchView`, or an observer's, with `isObserver` and `viewAs` saying whose |

**Edits.** The `kind` of the edit inside an `edit` message is one of these, and each is a record in `AgentWars.Core/Edits`:

| `kind` | What it does |
|---|---|
| `assignOrder`, `cancelOrder` | Gives a unit a standing order, or takes it away |
| `setQueue` | Replaces the whole build queue of a hex |
| `keepBuilding` | Turns Keep building on or off for a hex |
| `placeHire`, `removeHire` | Places an order to raise or rehire mercenaries, or withdraws one by its number |
| `dismissMercenary` | Dismisses a mercenary |
| `setCargoSlot` | Loads a land unit into a slot of a ship or an air unit, replaces the unit in it, or unloads the slot |

**Messages.** `MessageFeed` sends the messages apart from the views, after every send of views to all clients, and once more when the match has ended, before `matchEnded`. A client gets its whole history when it first holds a seat or observes, and when its row of the visibility table or its seat changes, which is when a seat is reclaimed or the match ends. After that it gets only the lines newer than its last. The side an observer watches as is not part of the key, because an observer reads the same lines whatever side it watches. `MessageVisibility` in `AgentWars.Core/Views` is the table: a player reads Public, its own lines and every line between two AI seats, a watcher of a match with no human playing also reads every line that involves an AI, and after the match everyone does, and every direct message too when the match reveals them.

**Messages and agreements in a view.** The view of a human seat holds `Diplomacy` (`SeatDiplomacy`): whether it may write to Public, whom it may write to, its own drafts and the state of each agreement that an AI commander has with it. `SeatDiplomacy` holds no terms, reasons, decisions, stances, zones or third sides, and an observer's view has none. Every human client gets those in `relations` messages instead (see Messages above and the protocol table), which no AI side reads.

**Views.** Every seated client gets a new `seatView` after each accepted request, settled consultation, dropped player and resolved turn. The exceptions are an accepted `edit`, which is answered to its own seat only unless it is a dismissal, an accepted `editBatch`, which holds no dismissal and is always answered to its own seat only, and an accepted `stageMessage` or `cancelMessage`, which is always answered to its own seat only, because a draft is private to its writer.

A `MatchView` holds the seat's own units (each with its birth hex and origin flag code), orders, queues, credits and hires, what it knows of control, fortifications and damage, its last turn report, the other units in sight (each with its origin flag code, never its birth hex) and, with fog on, its intel. The birth records of a human's units go beside the view, never inside it: `UnitBirth` in `AgentWars.Core/Views`, worked out by `UnitBirths`, kept for the casualties of the last turn by `BirthLedger` in the host (a match that the console, the client or a hosted game loads seeds it from the file's frame of the turn before, which `LoadedBirths` reads before the database opens, and the view of every side names the casualties of every seat's report), and carried in `Births` of the view updates, `MatchEnded` and the client's updates. No AI side gets them (see [multiplayer-v1.md](multiplayer-v1.md), Fog of War and Views). Each view is complete, so a client that reads slowly may get only the newest of several. The seat statuses in it give each seat's ID, kind, nickname and phase: vacant, planning, ready, in a battle or waiting. A client with no seat gets no views.

**Ready.** There is no message for draft moves. A second `ready` in the same turn replaces the first.

- A `ready` with a bad order of any kind, or with two orders of one kind for one unit, is refused as a whole with the reason, so the player can fix it. The host drops bad rows one by one only for an AI plan ([multiplayer-v1.md](multiplayer-v1.md), Plans and Ready).
- A `ready`, `edit`, `editBatch`, `unready`, `stageMessage` or `cancelMessage` that names a turn other than the current one is rejected as a stale turn.
- An `edit`, `editBatch`, `stageMessage` or `cancelMessage` while the seat is Ready is rejected until the seat sends `unready`. A seat that is out has no Ready that counts here. From a client that observes, the same four are rejected as `observeRefused`, except that a knocked-out player who watches while others play may still write when the match allows it.
- A `changeOptions` from any client but the holder of the host seat is rejected as `notHostSeat`. `SessionOptions.HostSeat` names it: the first human seat in a match that the runner or a solo client makes, the host player's own seat in a hosted game, and none on a dedicated host. With no human seat, the observer on the connection that `LocalMatch` attached with `local: true` may send both requests, and a connection from a socket never can (`ClientConnection.IsLocal`, `OptionRequests.MayChange`). A set of allowances that is missing, or has a value that no name stands for, is rejected as `invalidOptions`, which only an in-process client can send. An accepted change goes to every client as a new view, and each `seatView` and `observerView` carries `canChangeOptions`, set for the holder of the host seat only.
- A `stageMessage` that the message rules refuse is rejected as `messageRefused`, with the rule's text as its detail. The sender is always the seat that the connection holds. `MessageAudience` in `AgentWars.Core/Diplomacy` says who may write to whom: an active human to every other active side, and to Public when another human is in the match.
- The drafts of the seats that are Ready go out as messages of the turn at the very start of its resolution, in seat order and then in the order of writing. The drafts of a seat that is not Ready wait, and those of a player who was Ready and then dropped go out with its orders. A knocked-out human that may write has its drafts sent at every resolution.
- A `ready` from a seat that is out commits nothing, and its edits are refused.
- An `editBatch` is checked once: the observer, battle, seat, turn and Ready rules of an `edit`, then that it holds 1 to 4096 edits, only `setQueue` and `keepBuilding`, and none with a queue over 100 entries. A batch that fails a check changes nothing. Otherwise its edits apply one by one in order, each as a single edit would, and a refused one does not stop the rest, as the reference writes each hex on its own.

**Rejections.** A refused request changes nothing, and the client stays connected. The one exception is a build queue edit with entries that cannot be built there: the other entries apply, the rejection gives the reason for the first skipped entry, and the seat's new `seatView` follows it. An `editBatch` in which some edits could not apply in full gets one rejection, with the first refusal's reason, and one `seatView`. The naval rows that keep the queued ships of a seaport without sea access are the exception: the batch applies the queue as a single edit would and reports nothing for them.

The reasons are in `RejectionReason`. An order for another seat's unit and an order for a unit that does not exist get the same text, so a rejection never reveals a hidden unit. A message that cannot be decoded is different: the host drops that client.

### Connections as Built

What players see of this is in [multiplayer-v1.md](multiplayer-v1.md), Joining and Rejoining.

**Two transports** are behind `ITransport`. The in-process one passes the same records through channels that have no limit. An in-process client that stops reading is not cut off, and its unread messages stay in memory. The rest of this section is about the socket.

#### The Encrypted Socket

Every socket connection runs inside TLS 1.2 or 1.3, and a plain one cannot be made: `SecureChannel` is the only code that takes the stream of a socket, and `SocketTransport` has one constructor, which takes the `SecureConnection` that a finished handshake returns (a guardrail test checks both).

It sends one UTF-8 JSON message per line, at most 1 MB (`SocketLimits.MaxLineBytes`), counted after decryption. The opening view of a six-seat global match with fog off is about 10 KB, and a view grows as hexes are explored, units are built and orders get longer routes.

The largest late view measured, with fog on, every hex of the global map explored and held, every seat at its largest unit caps and 60-turn marches, is about 0.4 MB. With a combat report larger than any turn can produce it is about 0.65 MB. Tests keep the first below half the limit and the second below three quarters, because a view over the limit would cut its client off, and every attempt to rejoin would fail the same way.

#### The Handshake

The host makes a certificate for each run (`HostCertificate`: ECDSA on P-256, `CN=agent-wars`, valid from a day ago for ten years). It is exported as PFX and loaded again in memory, because the certificate that the system makes fails the handshake on Windows, and it is never written to a file.

Nobody vouches for it, so a client accepts any certificate for the handshake only, refuses a missing one, and keeps the SHA-256 hash of the whole certificate as the connection's fingerprint. The connection counts as unchecked until a sign-in has compared the fingerprints, so TLS alone keeps out somebody who only listens and does not stop one who sits between the two computers. The client sends the fixed server name `agent-wars`, so the address that a player typed never leaves the computer in the handshake.

Renegotiation and resumption are off. Each run has its own certificate, so resuming gains nothing, and a TLS 1.3 host on Windows then sends no session tickets after the handshake. A handshake that is not finished in 10 seconds ends, and no more than 8 run at once (`SecureChannelSettings`). `SocketListener.AcceptAsync` returns the accepted socket and does not run the handshake, so one silent client cannot hold up the others: `SocketAccepting` runs each in its own task. A failed handshake raises `SecureChannelException`, whose message is fixed, and logs one line with the type of the cause and no address.

An encrypted stream allows one write at a time, so `SocketTransport` sends through a gate and flushes after each line.

A close ends the sending side of the socket before it closes it, and a close with no receive running first discards the bytes that arrived unread (at most 1 MiB). A socket closed with a read pending, or with unread bytes, is reset instead, and on Windows a reset drops what the other side has received and not read yet, such as a goodbye sent just before the close.

#### Where the Host Listens

`SocketListener` takes a `ListenScope`: `ThisComputer` (the default, the IPv4 loopback address) or `EveryNetwork` (all interfaces, on IPv6 in dual mode when the system has IPv6). `ListenAddresses` is the one class that maps a scope to an address, so a test checks the choice without opening a socket. `--listen network`, `listen` in a dedicated host's settings file and the client's Open to players choose `EveryNetwork`. `SocketConnector` makes one attempt to a `HostAddress` (a name or IPv4 address with an optional port, or an IPv6 address in brackets, at most 255 characters); `ConnectionRetry` is the caller's own loop over refused sockets, and `FirstConnection` tries a handshake again only when it ran out of time (`SecureChannelException.TimedOut`). `OwnAddresses` lists this computer's usable addresses, private IPv4 first, from its own interfaces only.

#### Limits on What a Stranger Can Cost

Every byte from a socket is hostile:

- A line over the limit ends the connection before it is decoded (`SocketTransport` takes its first limit in its constructor and can raise it once, to 1 MB). `MessageCodec` refuses nesting deeper than 32 levels, which the largest legal view and order set stay well under (`MessageLimitTests`), and logs only the kind of a failure, because a JSON error can quote its input. No connection logs a whole exception.
- `SocketAccepting` runs each handshake in its own task, with at most 8 handshakes at once and 4 from one address (`HandshakeLimiter`, counting an IPv4 address, also in its mapped form, or the first 64 bits of an IPv6 address as one: `AddressGroup`). One failed connection never ends the loop, and a broken listener ends only the accepting: the match goes on with its players.
- `ClientConnection` slows a socket client that sends more than 40 requests a second (a token bucket with a burst of 400, `RequestRate`, on the session's clock), and stops reading from it while 32 requests or 2 MiB are read and not yet handled (`RequestBudget`). The session gives the room back after it handled each request. The client is never cut off for either. With at most 12 signed-in clients that stays under the 1,024 events of the session's queue. A client of the host's own process has neither limit.

#### Signing In as Built

`SocketAccepting` hands each finished handshake to `ConnectionGate` (`AgentWars.Host/Connections`), which owns the connection until it has signed in and gives a session nothing before.

- **The messages** are two polymorphic families of their own, apart from `HostMessage` and `ClientMessage`: the client may send only `signIn`, and the host `greeting`, `welcome` and `refused`.
- **The framing.** A connection starts as a `SocketTransport` of those families with a first line limit of 4 KiB (`SignInLimits`). `SocketTransport.Reframe` gives the same stream the game's messages once the gate has admitted it. The transports share one `SocketLine`, which holds the stream, the framing and the limits, so no byte that was already read is lost.
- **The order of the checks** is the version, then the password or the token, then the map, then room. The gate answers one reason at a time.
- **Wrong proofs** count against the address (`FailureLedger`: 5 within a minute block it for a minute, 256 addresses remembered, and a valid token is never asked about it). The gate waits a second before it says so, and logs refusals once a minute for each reason (`RefusalLog`).
- **A proof** is an HMAC-SHA-256 (`SignInProof`) over a label of its own kind, the protocol number, the SHA-256 fingerprint of the host's certificate as the sender's own side sees it, both nonces, the salt, the run's ID and the player's ID, each field written with its length first. The key is the stretched password (`PasswordKey`) or the token. `ProofContext` refuses a fingerprint that is not 32 bytes and has no default.
- **The client's side** is `SignInClient`. It checks the host's proof before it uses anything else of the `welcome`. It stops without sending anything when it typed a password and the host asks for none, or when the run's ID is not the one that issued its token. It never retries by itself.
- **The players** of a run are in `PlayerRegister` (ID, name, token, the seat kept for each, order of sign-in, connected or away) under one lock. It forgets a player without a token when their connection ends. The session and the gate share one (`HostSession.Players`).
- **The texts** of the refusals are in `RefusalTexts` and the one warning in `ConnectionWarning`, both in `AgentWars.Host/Protocol`, because the console prints them and the client hands them to Presentation as strings.
- **The game version** that both sides compare is the `Version` of the host project, which a guardrail test keeps equal to `config/version` of the Godot project and to the `Version` of the client project, whose version the title screen, the About tab and the client's log header show.

#### Kept Seats as Built

- `SeatClaims.TryClaim` asks the register to give a signed-in player the seat (`TryTakeSeat`: one step that refuses a seat kept for another player with `SeatKept` and issues the token, which goes to that client in a `seatToken`).
- `ClientRoster` attaches each connection. A returning player's connection takes the seat through `SeatClaims.Return` in the same loop step in which `ClientConnection.Retire` cuts the old one off, so the seat is never vacant and the old connection's drop finds nothing to free.
- `HostControl` answers whose client makes the host's choices (the host seat, or on a dedicated host the first connected player with a human seat), and `PlayerRequests` handles `releaseSeat` and `removePlayer`.

#### Goodbyes and Heartbeats

Every end that the host chooses sends a `goodbye` first:

- `SessionClosing` says `matchOver` after a normal end, or hands the connections back when a lobby can follow. After a cancelled match it says the session's own reason: `hostLeft` where a player hosts, and `hostStopped` otherwise. After a failed match it says `hostFailed`, which tells the guests that an error on the host ended the match and that the host's log has the details. A fault is logged once, with its stack, by the first place that catches it (`LoggedFaults`), and the layers above write one short line.
- `PlayerRequests` says `removed`, `ClientRoster` says `replaced` to the older connection of a returning player, and `SeatlessRelease` says `noSeat`.

**Closing a connection.** `ClientConnection.Retire` queues the goodbye, reads nothing more from the connection and cuts it off once the goodbye is out and, for a socket, the client has closed, or after two seconds for each of the two steps. A close that was asked for takes two seconds in all: from the moment the session's outer token is cancelled, or at once for a match that did not end by its own rules, both waits share one two-second grace period (`FlushAsync`). The normal end still waits up to 30 seconds for a slow client to take its last messages, and two seconds more for it to close.

**The heartbeat.** A socket connection (`ITransport.IsRemote`) has a `Heartbeat` on each side, outside the session's loop. A connection inside the process has none.

- It pings every 5 seconds, and a connection from which nothing at all has arrived for 20 seconds counts as lost. Any received byte is a sign of life (`ITransport.Progress`, counted by `SocketLine`), so a big view over a slow line does not cost a healthy player the connection.
- A line that has begun and does not end within two minutes (`Heartbeat.LineTime`, on top of the line limit) counts as lost too, so a peer that trickles bytes is still bounded.
- The host's read loop answers a `ping` and notes a `pong` itself, so neither takes room in the cap on unhandled requests. It stops the silence clock while the rate limit or that cap holds it back, and starts again from zero when it reads on, so a client whose pong waits unread is never blamed.
- The latest round trip is kept for the Players tab (`ClientConnection.RoundTrip`, `SeatClient.RoundTrip`).

#### Clocks and the Pause as Built

`HostClocks` (`AgentWars.Host/Sessions/Clocks`) holds the turn clock, the beat clock and the offer clock of a session.

- Each countdown is a `SessionClock` that waits on the session's `TimeProvider` and posts `ClockElapsed` with the number of its start, and the loop ignores an event of an older start.
- The loop calls `HostClocks.Reconcile` at the top of each pass, so a drop, a removal, a battle or the next turn counts without an event of its own, and only the loop changes match state. `TurnCycle.PlanningOpen` says whether the humans may plan now.
- A client's draft orders are asked for with `sendNow` and answered with `timedReady` or `timedBeatReady`, and the five seconds that the host waits are a `DraftWindow`.

`MatchPause` (`AgentWars.Host/Sessions/Pausing`) is reconciled at the top of each pass, before the clocks.

- It sets `Holds` from who holds a seat, which seats were claimed once, the options for a drop and for nobody connected, and the answers of the person in control (`answerDrop`, `waitForPlayer`).
- While it holds, `TurnCycle` resolves nothing, starts no consultation, battle or offer and refuses `startBattle`. `TurnCycle.PlanningOpen` is false, which stops the turn clock, and the beat and offer clocks stop.
- It saves the match when a pause begins, and sends `matchPause` to every seated client when the facts, the audience or who may answer change. On a dedicated host it runs a `SessionClock` of two minutes, after which the other seated players may answer.
- `BattleLeaving` takes back the absent parties' plans and then exits, for an explicit answer of standing orders or an opened seat.

`StandInSeats` (`AgentWars.Host/Sessions/StandIns`) hands a seat to the stand-in commander and gives it back. The rules are in [multiplayer-v1.md](multiplayer-v1.md), The Stand-In Commander.

#### The Client's Side

`RemoteConnection` (`AgentWars.Host/Clients`) is the one object that a client of another computer holds.

- It opens the connection (`SocketConnector.ConnectOnceAsync`, or a test's `HostConnector`), checks that the certificate is the first connection's before any proof is sent, signs in with `SignInClient`, and gives a new `SeatClient` each connection. It reads each in order through `TryRead`, and the end of a connection is told by `State` and never by `ConnectionClosed`.
- The first connection runs in `FirstConnection`, which starts again from a new socket when the handshake ran out of time or the sign-in got no answer, until `FirstConnectTimeout` (30 seconds) is over. The system accepts a socket before the host's accept loop does, so a host that is busy or still starting looks like this. A refusal, or a program that is no host, ends it at once. `HostMatch` logs `Listening on port N` only once its accept loop runs.
- Its supervisor task waits for `SeatClient.Closed`, reads the goodbye that a tap on the client's reading thread noted, and either ends (goodbye, no token) or runs `ReconnectSchedule`.
- `SeatClient` bounds what it reads: `HostMessageLimits` for lists and texts, and `UpdateBacklog` for 1,024 updates or 64 MiB.
- `LobbyRequests` and `HostControls` (`SeatClient.Lobby` and `SeatClient.Controls`) hold the requests that a player makes before a match and about other players.
- `RecentGames` and `KeyFile` share `AtomicFile`, which writes to a temporary file and moves it over the real one.

---

## Threading Model

| Thread | Owns | Talks to others by |
|---|---|---|
| Godot main thread | Scene tree, rendering, input, UI | Sends requests through `SeatClient`; polls its `TryRead` once each frame and applies the updates |
| Client reading loop | Reading the host's messages, pairing views with playbacks | A queue that `SeatClient.TryRead` empties on the main thread |
| Host game service | Turn resolution, pre-computation, briefings, view projection | `async`/`await`; returns immutable results |
| Database worker | All SQLite access | One request queue, one writer |
| Commander pool | OpenRouter calls for every AI seat, run concurrently | `async`/`await` with per-seat deadlines and cancellation |
| Network I/O (socket transport only) | Reading and writing messages | Queues into the host or the client |
| Map load worker (client) | Reading the map and elevation packs, building the surface and its images, for a map or a battle | A `Task` that the main thread polls each frame. Image creation goes through `EngineGate`, and a closed gate stops a late worker (see Map Rendering) |

Godot's scene tree is not thread-safe. Nothing off the main thread touches a node.

**Concurrent AI planning is preserved.** As in the reference, AI consultations run while humans plan. The reference starts them once its one human's resolution playback finishes. The host can't wait on every client's playback, so it starts them when resolution and pre-computation finish. The turn resolves when every human seat is Ready and every AI consultation has settled or timed out.

---

## Map and Data

- **Packs.** The port reads the reference's generated packs from `data/generated/`. They are committed here as zips, byte for byte as at `v3.10.3`. The elevation packs are the port's own and sit beside them. `data/generated/SHA256SUMS` lists the checksum of every pack, of both kinds. `GameMapLoader` reads the zips directly, and [terrain-pipeline.md](terrain-pipeline.md) says how. `python -m tools.generated_packs verify` checks them, and `unpack` extracts the JSON, which git ignores (decided December 12, 2026). The reference's packs are terrain, regional manifests, weather, naming, road and rail, landmasses and the hillshade basemap. Formats change only when a pack is regenerated on purpose.
- **A loaded map is a value.** `GameMapLoader.Load` returns an immutable `GameMap`, and code receives the map as a parameter. Nothing holds a current map, because several matches can share one process. The weather pack is read into `GameMap.Weather`. `GameMapLoader` reads neither the road and rail packs nor the hillshade, and the client reads the road and rail display vectors itself (`AgentWars.Presentation/Lines`).
- **H3.** pocketken.H3 replaces h3-js, behind the port's own types. See Hex Geometry as Built below.
- **One new pack: elevation.** The hillshade basemap is a set of shaded pictures with no heights in it, so the 3D map has elevation packs of its own, built for all 24 maps (see Map Rendering below).
- **Rendering.** A tilted 3D map with real relief, decided December 11, 2026, built as a proof in G2.4 and accepted by the user ([devleopment-plan-godot-v2.md](devleopment-plan-godot-v2.md)). See Map Rendering below.
- **The 180° meridian.** Every route, battle and selection draws correctly across it from the start: the global map wraps, and a battle uses a projection with no seam. The reference still has two Known Deviations there.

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
| GMTED2010 | `gmted2010/` | Elevation. Mostly breakline emphasis (`bln075`), with systematic subsample (`dsc075`) where that is missing and `dsc300` for Antarctica | 7.5 arc-seconds, about 230 m. Antarctica is 30 arc-seconds, and has no heights between 56°S and 70°S |
| EarthEnv land cover | `consensus_full_class_1.tif` to `_12.tif` | Percent cover for each of 12 classes, from 56°S to 90°N | 30 arc-seconds, about 1 km |
| EarthEnv topography | `elevation_`, `slope_` and `tri_` files | Elevation, slope and ruggedness, as minimum and maximum, from 56°S to 84°N | 2.5 arc-minutes, about 5 km |
| CHELSA V2.1 | `chelsea/` (spelled that way) | Monthly mean temperature and precipitation, 1981 to 2010. No other climate fields | 30 arc-seconds, about 1 km |
| Natural Earth 10m | `ne_10m_*` | Coasts, oceans, lakes, borders, places, urban areas, roads, rails, airports, ports and named regions | Vector, for 1:10 million maps |

**How the pipelines find it.** They use `F:/Data` unless told otherwise: `--data-root` for most commands, `--gmted-dir` for GMTED2010, the `CHELSA_DIR` environment variable for weather, and a field in the terrain pipeline's `config.py` for classification. The pipeline README files give the details.

**Rules for using it:**

- Treat the folder as read-only, and never commit anything from it.
- The committed packs must be enough to build, test and play. A fresh clone and the automatic checks never need this folder.
- GMTED2010 has no heights between 56°S and 70°S, so land there reads as sea level and makes a cliff of about 2,000 m at 70°S. The elevation packs fill that land from its neighbors and the hillshade does not ([tools/basemap_pipeline](../tools/basemap_pipeline/README.md), The Antarctica Gap).
- A finer output grid than the source adds file size, not detail. GMTED2010 supports about zoom 9, and land cover stops near 1 km.
- Data the rules read, such as terrain classes and weather, stayed as the reference generated it until the core passed its parity gate on December 19, 2026. Changing it is allowed now, on purpose and in its own change, with the tests that read it. Data that only the client draws may be regenerated at any time.
- Some files in the folder must not be used. [licensing-and-data-v1.md](licensing-and-data-v1.md) names them.

---

## Map Rendering

*The terrain was built in G2.4 and accepted by the user on December 12, 2026. A match draws on it since G4.1. What the user accepted is listed in [devleopment-plan-godot-v2.md](devleopment-plan-godot-v2.md), Step 2. The look is in [ux-specification.md](ux-specification.md), Map Look and Camera.*

Relief needs geometry. A shaded picture under a tilted camera has no silhouettes, and nothing for a token to hover over. The port ships heights, not meshes, and raises a plain grid when it draws. The code is in `AgentWars.Presentation/Surface`, `Elevation`, `Map`, `Lines`, `Names` and `Symbols` (the outline, filled region and winding helpers that the splash screen's letters use), which hold the math and no Godot types, and `AgentWars.Godot/Terrain`, which holds the nodes, the shader and the camera.

### Elevation Tiles

The basemap pipeline in `tools/` reads the GMTED2010 elevation that the hillshade is built from and writes tiles of heights in meters, in the same tile grid and zip layout as the hillshade packs ([terrain-pipeline.md](terrain-pipeline.md), Elevation, and the pipeline's README for the byte layout). The sources never ship: they are about 30 GB (see Raw Source Data above).

One level for each map is not enough, because a battle can open on almost any land hex and its cells are 343 times smaller than strategic ones. So each map has two levels:

| Map scale | Strategic hex, flat to flat | Battle cell | Strategic level | Battle level | Built |
|---|---|---|---|---|---|
| Global (resolution 1) | About 840 km | About 45 km (resolution 4) | Zoom 5 | Zoom 6 | 78 MiB |
| Larger regions (resolution 2) | About 320 km | About 17 km (resolution 5) | Zoom 5 | Zoom 7 | 7 to 70 MiB each |
| Smaller regions (resolution 3) | About 120 km | About 6.5 km (resolution 6) | Zoom 6 | Zoom 8 | 2 to 25 MiB each |

Sizes of hexes are H3 averages. The global map's two levels are 18.9 MB at zoom 5 and 62.3 MB at zoom 6, and Western Europe's are 1.6 MB at zoom 6 and 13.6 MB at zoom 8, in compressed zip bytes. All 24 packs together are 457 MiB, and Eastern Europe, which is almost a full turn wide, is the largest region at 70 MiB.

The user accepted these zooms on December 12, 2026. Zoom 9 would be about 55 MB for Western Europe alone, and GMTED2010 supports about zoom 9, so go finer only if a battle looks flat or blocky.

- **Water comes from the water mask, not from height.** GMTED2010 has land below sea level (the Netherlands, for example), so a water plane at height zero would flood it. Water cells are set flat.
- **Heights are read as raw 16-bit values.** Godot's PNG importer keeps only 8 bits per channel, which turns slopes into steps. The client reads the tile bytes itself and builds single-channel 16-bit images.
- **Antarctica is filled.** The source has no heights between 56 degrees S and 70 degrees S, so the elevation tiles fill that land from its neighbors. The hillshade still shows the gap.

### The Display Frame and the World Unit

The client lays everything out on one display frame, a grid of texels in a projection. `SurfaceFrame` holds the projection, the plane position of the north-west corner, the texel size, the number of columns and rows, and whether the frame wraps. `SurfaceBuilder` samples the heights, the water, the cell number of every texel and the distance to the nearest cell border once, off the main thread, and the result, `MapSurface`, is a value.

- **The world unit.** A strategic hex is 10 units wide on every map, and a battle cell about 10 units wide at its own resolution, so cameras, tokens and clearances have the same sizes everywhere.
- **Projections.** The global and regional maps use Miller, which the user chose over Web Mercator on December 12, 2026. The frame converts between plane and world with one set of functions, so another cylindrical projection fits behind the same interface. A battle uses an azimuthal projection centered on its hex, which is true to scale at the center and has no seam anywhere.
- **What a frame covers.** The global frame runs from pole to pole. A region's frame is the box of its hexes grown by 5% in degrees on each side, and never more than 360 degrees wide, so no ground is drawn twice. The box runs on to the pole for Eastern Europe, the one region whose hexes hold it.
- **Texels.** The global frame is 8,192 by about 6,000 texels at zoom 5, and Western Europe about 1,400 by 1,300 at zoom 6. A battle frame has 1,024 texels along its longer side, cut from the battle level with smooth sampling.
- **Cell numbers.** A texel stores the number of the cell it lies in, and a number is an index into the surface's cell list. The shader reads them. Picking does not, because a texel near an edge can hold points of two cells.

### Relief

- **The mesh.** A grid of at most 2,048 columns, always a multiple of 16, in 16 by 16 chunks, each square split along its north-east to south-west diagonal. A vertex shader raises each vertex from the height image and derives the normals from the same heights, so the shader and `DrawnGround` agree on the surface.
- **Culling.** Godot culls by the flat mesh's bounds, because it doesn't know what the shader does. Each chunk sets `custom_aabb` to its raised height, from the heights' range on the CPU.
- **Border glow.** `CellEdgeTable` gives each cell the line of each of its edges, as a unit normal and a distance from the cell's middle, and the neighbor across it. It is made once for a map, when the first board is drawn. `BorderGlow` sets a bit for each glowing edge from the board's known controllers, and `BorderGlowLayer` uploads the two textures, the masks only when they change. `border_glow.gdshaderinc` composites the glow under the territory border in the terrain shader, as emission, and reads only the edges that a cell's mask names, so a pixel with no glow costs one read.
- **Out of sight dimming.** The flags texture of the cells holds 255 in alpha on a hex that is explored and out of sight. The terrain shader dims such a hex under the coastline and every mark, the street grid dims its overlay, and the model shaders look up the hex under each model's origin (`dimming_cell.gdshaderinc`, with the terrain's two cell textures) and dim the model's lit color, with its snow.
- **Front lines.** `FrontLines.Of` lists the hex edges between opposing units of a board, and `FrontLineStrips` turns them into a strip along each edge, mitred where strips meet at a corner and round at a loose end, one mesh for each terrain column. `FrontLineLayer` rebuilds them only when the set of edges changes. They are an overlay whose depth is moved toward the camera (`front_line.gdshader`) and not part of the terrain's colors, because city blocks would hide most of a line on the ground.
- **Miniature look.** One quad over the whole view redraws the opaque picture blurred in a band at the top, by the camera's tilt (`miniature_blur.gdshader`). It follows the screen and not the depth, so it is not the engine's depth of field, which would blur pieces and names. Its draw priority is under the street grid and every line: the picture that it reads holds no see-through overlay, so whatever was drawn before it would vanish where the blur is full. It leaves out each sample that is nearer than the pixel, because pieces write their depth before the opaque picture is taken and would leave dark rings.
- **Detail.** One grid and no levels of detail. It met the frame time target (see Measured Frame Times), so there is no terrain plugin either.
- **Lighting.** The engine lights the surface over plain terrain colors, with one low, warm sun (36 degrees high, energy 1.45) and an ambient light. The sun's orthogonal shadows have a blur of 1.5. Two blended splits with a softer filter were tried and cost 2 to 3 ms at the global map's wide view, which is already over the target, so the shadows stayed orthogonal. Screen-space ambient occlusion (radius 1.2 units) darkens valleys and the feet of trees where the renderer is Forward+, within the band that `MapLookBands` gives, which is the nearest quarter of the camera's range (the close and closest views), because the wider views had no frame time to spare and a radius of 1.2 units is under a pixel there. The engine fades it out between two distances from the camera, 50 and 300 units by default, so `LookBands` sets them beyond the farthest ground in view at the edge of the band. `LookBands` sets the shadow reach, the occlusion's switch and the terrain shader's glint, materials, haze and waves each frame, only when they change. A match, the map proof and the new-game preview each run one, and a new terrain, such as a battle's, gets every shader value again. `MapLight` in `AgentWars.Presentation/Map` computes the ambient light so that flat ground gets exactly the light that the earlier, higher sun gave it, and the palette's colors do not change; slopes that face the sun are a little brighter and the shadows longer. The background beyond the map's edge is the lit unexplored sea, computed from the same numbers. Borders, home lines, coins and marks are not lit, so a seat's color shows on the screen as it is. Shadows reach 1.5 times the camera's distance, because a longer reach missed the frame time target. The hillshade is not the 3D map's texture, because its shadows are painted in and the surface would be shaded twice. The season tints the sun, the ambient light and the background together in linear light (`SeasonLight.At`, from the date and the latitude in the middle of the view; `LookBands` fades it and `MapLighting.Tint` applies it). A channel that would pass 1 moves into the light's energy.
- **Haze.** The haze toward the far edge of the view is drawn by the map's own shaders (`haze.gdshaderinc`, included by the terrain, line and hint shaders) and not by the engine's fog, because the fog would also tint the pieces, the territory borders and the names, whose seat colors must show as they are. A lit shader scales its albedo by one minus the haze and adds the haze color as emission, so the screen color moves toward the haze color whatever the light, and the terrain keeps its marks' emission; the line shader mixes its color. `LookBands` gives `TerrainView.SetHaze` the strength (`MapHaze`) and the pose distance when they change.
- **Water.** The shallow band along coasts reads a coarse grid of distances to land (`ShoreDistanceGrid`, a quarter of the surface's size, built on the loading worker with a two-pass chamfer distance that runs twice over the columns of a wrapping map, uploaded as an 8-bit texture with linear filtering), and the sun's glint is drawn as emission from the sun's direction in `sea_look.gdshaderinc`, because a lower roughness and a specular on water would also lift the open sea's colors over its whole surface. `LookBands` sets the glint's strength each frame, only when it changed by more than 0.01.
- **Weather.** Each cell's weather is one texel of a row that the terrain reads by cell number (`WeatherCellTable`), so a treatment stops at the hex border with no extra geometry. The soft effects read a coarse grid of the whole map (`WeatherGrid`, a quarter of the surface's size: rain, snow, heat and the depth of cloud), built on a worker when the weather changes and polled by `MapWeather`, the weather node of each `MapScene`. `WeatherUniforms` holds the textures, strengths and clock, and every material that includes `weather_look.gdshaderinc` is registered with it; one that is not draws no weather. Draw priorities are in `MapDrawOrder`. The cloud (`CloudDecks`, `cloud_deck.gdshader`) is two coarse copies of each cloudy terrain chunk, about one vertex a unit, in the chunk's column; its vertex shader raises them over the highest ground around each vertex, and it reads the opaque depth to leave the selected hex clear. The falling rain and snow (`WeatherParticles`, `rain.gdshader`, `snow.gdshader`) are one `MultiMesh` for each kind, repeated in a window of 5 by 5 tiles of 40 units around the camera's look point (`ParticleField`); each shader moves its particle over time and hides it where the grid holds no rain or snow. The smoke over rubble (`SmokeLayer`, `smoke.gdshader`) is one `MultiMesh` for each terrain column that holds a plume, of 24 camera-facing puffs a plume, which the shader moves over its own clock, so the layer rebuilds only when the plumes change (`SmokeSources`). The heat shimmer (`HeatShimmer`, `heat_shimmer.gdshader`) is a full-screen quad drawn first in the transparent pass, which redraws the opaque picture with waves where the ground behind a pixel is hot.
- **Ground materials.** The ground's materials are read in the terrain shader: the ground row of the cell texture holds a material code (`TerrainMaterials.CodeOf`, 0 for none) in its alpha, and `ground_materials.gdshaderinc` varies the cell's own color by a straight function of one tileable noise (`GroundDetail`, with mipmaps) by the material's strength, so each class averages to its palette color and the new-game preview's tinted homes keep their tint. On a wrapping map each tile length is rounded to fit the world's width.

### Exaggeration

True scale looks flat: the Alps are under 5 km high, and a Western Europe hex is 120 km across. Each map scale has a Default exaggeration, set in the shader. The user accepted the values in the table on December 12, 2026.

| Scale | Strategic map, Default | Battle, Default |
|---|---|---|
| Global (resolution 1, battles at 4) | 30 | 3.5 |
| Larger regions (resolution 2, battles at 5) | 15 | 2 |
| Smaller regions (resolution 3, battles at 6) | 10 | 1.5 |

Smaller hexes need less, because the same mountain fills more of the hex.

The player's Relief exaggeration setting ([ux-specification.md](ux-specification.md), Map Look) picks the value from the Default: Off uses 1 (true heights), Default uses the table, and High doubles it. The setting belongs to the client and never reaches the host. When it changes, the shader value, the heights on the CPU, the culling bounds of the chunks and everything that stands on the ground change in the same frame, and no mesh or tile is rebuilt.

### Heights on the CPU

The client keeps the drawn level's heights in memory as well as on the graphics card, as meters plus 12,000 in 16 bits, and `DrawnGround` multiplies them by the exaggeration. One set of functions, height at a point, the highest height within a radius and the range of heights in a box, serves everything that isn't terrain:

- **Waves.** At the closest view the terrain shader raises and lowers the water's vertices by at most 0.12 units (three sines from `SeaLook`, rounded on a wrapping map so that the world's width holds a whole number of periods). The CPU's heights, picking and the pieces' height ignore them, because the rise is far under a piece's 3.2 units and a ray's tolerance. Only a mesh with at most 0.29 units between vertices moves them (`SeaLook.WaveHeightOn`, decided from the spacing and logged when the terrain is built: 0.137 on Western Europe and 0.234 on the global map, so both move), and a coarser one gets the waves in its normal only.
- **Picking.** A ray walks the squares of the mesh, tests both triangles of each square it crosses and takes the first hit. The client converts the hit to latitude and longitude and asks H3 for the cell. Intersecting a flat plane picks the wrong hex on any slope.
- **Unit pieces** hover with their underside 3.2 units above the ground, or the water, at the hex center, whatever lies around it (`PieceGeometry`). A visibility test, from 12 rotations at the camera's 55 degree tilt, finds the piece of every hex in view on both maps at Default and High (`PieceVisibilityTests`).
  - **The piece** (`UnitPiece`, `UnitPieceKit`) has a radius of 2 units, grown up to 1.75 times at the far views (`PieceGeometry.ScaleAt`), and one lit layer for each unit, up to 20, from one cached mesh for each count (`PieceMesh`). The top face has a ring and the flat symbol picture of `Assets/Units` for the unit's type, mirrored for AI seats and Neutral and never for the mixed pile. A count tab and a marker tab hold flat text (`PieceTabs`). A stalk and a foot join the underside to the ground at the hex center. The piece stays level and turns about its upright axis with the camera.
  - **Ground shadow.** Each piece has a decal with a radial gradient, on the render layer of the ground and water only (`MapLayers`), so pieces, hints and marks receive none. It shares the clustered renderer's budget with lights, which `project.godot` raises from 512 to 1,024 because a large match with six sides can show more piles than that.
  - **Picking** asks the piece's own shape (`PiecePick`) before the ground.
  - **Selection and hover.** Every ring of a selected piece turns gold, and the gold ring on the ground pulses on one shared clock (`SelectionMotion`, `SelectionPulse`). A selected stack rises by a plain height above its resting place (`UnitPiece.Lift`, `StackLifts`), which the stalk follows. A piece in flight is not lifted and keeps the height of its arc. The player's own pile under the pointer gets an outline (`HoverOutline`, `HoverOutlines`).
  - **Draw order.** Solid parts go through the transparent pass with a depth pre-pass at the priority `PieceBodies`, so that the place names, which are drawn without a depth test, lie under the pieces. The gold ground ring is drawn without a depth test too, at `SelectionRings`, above every line and below the airport, seaport and city marks, the names and the pieces, so the pieces cover it.
  - **The sample pieces** of the map proof and of battles are `UnitPiece`s of the same kit with no stalk or shadow. They turn with the camera (`TokenLayer.Update`, called each frame by `MapView`) and hover 1.7 units above the highest ground within their radius (`PieceGeometry.SampleHover`).
- **Terrain hints** stand on the surface.
- **Routes** are ribbons lifted 0.4 units above the surface.

The picking test compares the picked cells with the golden `latLngToCell` values, on the global map and Western Europe, at Default and High:

- The rays come from straight above, and from four sides at two angles from the ground: 55 degrees, the camera's tilt, and 32.5 degrees, the shallowest angle in the middle of the view.
- It leaves out points within one texel of a cell edge, and tilted rays that a ridge stops more than 0.001 units from the point.

### Cells, Territory and Fog

Hex edges, territory, exploration and selection are drawn by the terrain shader, so they lie on the relief without geometry of their own. What they look like is in [ux/map-surface.md](ux/map-surface.md). The shader reads the baked cell-number texture, the border distance and two small textures with one column for each cell:

- **`cell_colors`** holds the ground color, the territory border's color and the home line's color.
- **`cell_flags`** says whether the cell is unexplored, selected, and on the map. A change of selection updates only this texture.

In a match they come from the seat's view, and in the map proof from made-up sample content.

The shader draws in this order: ground or water, the thin hex edge, the territory border, the dashed home line and the selection outline. It tints no hex and draws no fog. An unexplored hex takes the neutral land or sea color instead of its terrain's.

The shader finds the border in one of two ways, so that it has no stairs at any distance:

- **Close to the ground,** up to about two texels for each pixel, it reads the four texels around a pixel and gives the stored border distance a sign, positive in the pixel's own cell and negative in the next one. The border is where that value is zero, so every line is straight. The slope of that value turns texels into pixels across the border, so a line is equally wide in every direction, although the tilt squeezes the ground.
- **Farther away,** the thin edge comes from the mean border distance of the pixel's area, which the filtered texture already holds. The territory border and the selection outline compare the cells of four points that lie their width away. Reading single texels here too made the global map's widest view about 4 ms slower.

Between 1.8 and 2.4 texels for each pixel the two blend. Both ways give a line the same width in pixels, so no line changes its thickness where one way ends, which can be in the middle of the screen. Both also cap the screen derivatives by the pixel's distance from the camera, because the derivatives jump at ridges.

### Terrain Hints

Hints are instanced meshes (`MultiMesh`), one batch for each terrain chunk, hint kind and heap shape that has instances (only rubble has more than one shape), as a child of its column, because Godot shows or culls a batch as a whole. `HintKinds` in `AgentWars.Presentation/Surface` is the table of what each terrain class gets (trees, dunes, rocks, grass tufts, ice floes and reeds), with counts, colors, sizes and the camera distance up to which each shows. A forest between the tropics draws its trees with the deciduous model (`ForestTrees`, `DeciduousTreeMesh`) in the places that an evergreen would take.

`HintPlacement` puts them from a hash of the cell ID, the kind and the hint's number, so a hex looks the same every time, and none stands in water, in another hex or under a piece. The trees keep the hash text of the first version, so they stand where they stood. The urban blocks are placed by `UrbanSpots` instead, in squares of their hex's street grid (`StreetLattice`) that lie in their own cells, one to a square ([ux/map-surface.md](ux/map-surface.md)).

`HintMeshes` builds the models in code, with flat normals and no asset file, and draws them lit and matte with each instance's own value in its color. The kinds that `HintKinds.ShadesSides` names have their triangles in `HintMeshData`, and `hint_lined.gdshader` (`hint_city.gdshader` for blocks and rubble) draws their sides at half the color and a thin line on each real edge (`HintEdges`); `hint.gdshader` draws the others.

A hex or cell takes a level from its neighbors of the same kind (`HintLevels`, `TerrainLevels`), worked out once when the map loads, which sets each kind's count, height and width (`HintKinds.StepOf`).

`HintLayer` makes the groups, rebuilds only the groups of the hexes whose explored state changed (a hex's spots are placed the first time it shows) and stands only those groups on the ground, moving every group only when the relief changes, and `ShowFor` switches a kind's groups on and off by the camera's distance, touching only a kind whose answer changed.

The blocks of a match's urban cells are hints of the kind `Block`, and the cells that lost their city carry hints of the kind `Rubble`, a heap of tilted slabs in one of four shapes, in one brown (`MapColors.Rubble`) that no palette changes, under the same switch. `hint_rubble.gdshader` (`hint_city.gdshader` with a `CINDER` define) lights some sides of a heap as cinders from a seed per instance (`RubbleCinders`), and the Smoke effect turns them off.

`UrbanSpots` reads each hex's urban cells once on the loading worker (those that are not airports or seaports, with the spot, or none for a named cell, a cell of water terrain or one with no clear street square), `UrbanBlockChanges` gives the hexes whose explored state or lost cities changed since the last board, with their blocks and their rubble (`UrbanBlocks`) and the cells that carry a heap, and `HintLayer.ShowBlocks` rebuilds only the chunks of those hexes. A cell with a heap shows no rubble disk, and neither does a wet cell that is not a port (`InfraMarks.Drawn`). A battle sends its blocks and heaps through `BattleBlocks`.

**Merging at a distance.** The strategic map merges neighboring blocks and heaps as the view pulls back ([ux/map-surface.md](ux/map-surface.md), Cities at a distance), and a battle never does. `MergedCities` cuts each hex's street squares into the groups of each merge step on the loading worker, and fits a block and a heap to each (`MergedGroupCutter`, `MergeGround`). `HintLayer` builds every step's groups with each board and keys them by step (`HintGroupKey`), so a zoom builds nothing: `CityStepView` only chooses each frame which of them show (`CityMergeScale`, `CityMergeBlend`), and tells the street, light and smoke layers.

The strategic map draws blocks and rubble with `hint_city_world.gdshader` and `hint_rubble_world.gdshader`, the same two shaders with a `CITY_MERGE` define that lets a model arrive or leave while the step changes, so a battle's shaders hold nothing of it.

Every group with per-instance shader values takes a slot of Godot's global shader buffer, whether it shows or not. All steps together can take about 4,000 on Western Europe, before a battle adds its own, and the default buffer holds 4,096. So `project.godot` doubles `limits/global_shader_variables/buffer_size` to 131,072, which holds 8,192.

Hints are decoration: they cast no shadow, never take a click, and no rule reads them.

### Endless Scrolling and the Zoom Limit

The global map wraps east and west. The terrain is 16 columns, each a sixteenth of the world's width, and the client places them around the camera each frame, so no end of the world is ever drawn. Everything that stands on the ground is a child of its column. A route is cut at column edges so that no ribbon spans the world. A click is picked at any copy of the world.

- **Zoom limit of the global map.** The zoom stops when the longest line across the camera's footprint reaches 0.91 of the world's width (0.9 until December 28, 2026, while the widest views were tilted, and no more than the 16 ground columns cover), so the east and west ends never show and the whole world is never on screen at once. That line has the same length at every rotation (`CameraLimits.MaxDistance`). What the columns limit is the footprint's reach east and west, which is shorter than that line at most rotations, so the zoom may go farther there, up to where that reach is 0.91 of the world (`CameraLimits.MaxDistanceAt`), and a turn at the widest zoom brings the camera in.
- **Zoom limit of a regional map or a battle.** It does not wrap, and the limit lets the whole map fit.
- **Window shape.** The limit is worked out again when the window changes shape. Home remembers the opening view as a share of the largest distance, so it shows the same ground in a window of any shape.
- **Far plane.** It sits 10% beyond the farthest ground in view and follows the distance and the window's shape. A fixed number would cut off the widest view of a large region in a tall window, which reaches more than 2,000 units.

### Battles

When a battle opens, the client builds a surface for the battle hex and its margin from the battle level: every tactical child of the hex and every cell within three rings whose parent is on the map, as in the pipeline's `battle_footprint`. It draws it with the same shader, picking, pieces and trees at the battle's own exaggeration. The strategic scene is hidden, not freed, so closing the battle returns at once with the old camera. A battle takes about one second to build on a worker.

In a match, `BattleHost` in `AgentWars.Godot/Battles` owns the sequence of a battle: it answers each offer at once for an observer, queues the host's battle updates in order, lets the turn finish on the world map, glides the world camera toward the hex while the scene loads on a worker, covers the world map and shows the battle's own `BattleMap` and camera, plays each beat through the playback script, and closes into the world map with the camera it had. Views and results of the match that arrive meanwhile are held (`HeldViews`) and shown in order when it closes. `BattleHeader` takes the top bar, `BattleEnding` and `BattleResultDialog` show the result, and `BattlePlayer`, `BattleWiring`, `BattleLoading`, `BattleHolds`, `BattleWorld` and `BattlePicture` hold the parts. The decisions and texts are in `AgentWars.Presentation/Battles` with tests, and sub-units take the place of units through `TacticalLossIds` so that the pieces and the playback of the world map draw them ([ux/tactical-battle-controls.md](ux/tactical-battle-controls.md)).

### The Loading Thread

A worker builds the map data, the surface and the images, and the main thread builds the nodes. The only engine calls the worker makes are for creating images, and `EngineGate` serializes them: closing the gate when the node leaves the tree stops a worker that is late. Nothing on the worker touches the scene tree, and no static field holds a map, a pack or a surface. A match shows its loading screen meanwhile. The minimap's picture is painted on the thread pool from plain bytes.

The core and presentation projects build optimized even in Debug, because the surface build runs about three and a half times faster that way. To step through the code, build with `-p:Optimize=false`.

When a map or battle cannot be loaded, the client logs the error and shows one sentence. It looks for `data/generated` in the project folder and then next to the program, and each time also in every folder above. The search is `PackFolderLocator` in `AgentWars.Core`, and the host program runs the same one from its own folder when `--data` is not given.

### Measured Frame Times

Measured on December 12, 2026 on the development machine (NVIDIA GeForce GTX 1060 6 GB, Windows) by `measure=<file>`, on the finished map. Each of the 8 configurations was run twice.

- **Window:** borderless at exactly 1,920 by 1,080, with V-Sync and the frame cap off and no MSAA (FXAA only).
- **Views:** three, for 5 seconds each after 60 warm-up frames, while the camera pans and turns. The global map's wide view is its widest allowed zoom, and a regional map's or a battle's is the whole map.

| Configuration | Wide, 99th percentile | Middle | Close |
|---|---|---|---|
| Global, Default | 11.3 to 12.6 ms | 10.1 to 10.2 ms | 8.3 ms |
| Global, High | 11.7 to 11.9 ms | 10.3 to 10.4 ms | 8.3 ms |
| Western Europe, Default | 9.1 ms | 11.6 to 13.0 ms | 8.3 to 8.4 ms |
| Western Europe, High | 9.3 to 9.4 ms | 11.6 to 13.2 ms | 8.6 to 9.3 ms |
| Eastern Europe, Default | 5.7 to 7.4 ms | 8.0 to 8.5 ms | 6.9 to 7.5 ms |
| Eastern Europe, High | 5.8 ms | 7.8 ms | 6.6 ms |
| Battle at the Alps (Western Europe) | 8.1 to 9.7 ms | 9.9 to 10.0 ms | 6.2 to 6.3 ms |
| Battle at the Himalaya (global) | 7.8 to 8.3 ms | 9.7 ms | 6.0 to 6.3 ms |

The target is a 99th percentile of at most 16.7 ms. Every value meets it on this machine, and the highest is 13.2 ms. Single frames were slower: one took 45 ms in the global map's wide view, and one 32 ms in Western Europe's close view.

**The finished console, panels and dialogs.** On December 14, 2026, `measure=` on the global map with six sides in a match (`match=global sides=6 seed=1`) gave a 99th percentile of 15.0 ms wide, 12.2 ms middle and 10.1 ms close, with a startup of 15.4 seconds and about 2 GB of working set. `python -m tools.measure_busy_map`, with model calls and saves running, gave 12.5, 10.9 and 8.4 ms on the global map and 9.3, 11.8 and 8.9 ms on Western Europe, with no failure and a worst frame of 16.5 ms.

With the weather, tech and production layers on, the first measurement was far over the target: 222 ms wide, 114 ms middle and 53 ms close. The cause was the labels of the inspection layer. It handed out its 600 label nodes in the order it met the hexes, so every node changed its text and the font shaped it again on every frame in which the camera moved, and it made hundreds of new nodes in one frame. `InspectionLayer` now keeps a node for each label, makes at most 30 new nodes in a frame and sets a position or visibility only when it changes, and its pool holds 2,500 nodes, enough for every hex of the global map. With the Production layer on the 99th percentile is 18.0 ms wide, 13.1 ms middle and 10.3 ms close. With Weather, Tech and Production all on it is 19.0, 13.7 and 10.5 ms, and with Weather or Tech alone it is at most 15.0 ms. The wide view of the Production layer shows about 700 labels at once and is still 1 to 2 ms over the target. A frame of 213 ms remains at the moment the layer is first switched on, when its nodes are made, and it stays in this list of what is left.

After the short visual pass was merged in, on the same day, two runs each of the same match measured the four views. With the default layers the 99th percentile was 15.6 to 16.9 ms wide, 13.1 to 13.4 ms middle, 10.6 ms close and 6.5 to 6.7 ms closest. With the Production layer on it was 17.8 ms wide, 14.0 to 14.3 ms middle, 10.9 to 11.1 ms close and 7.0 ms closest. The lines and names add about 1 ms to the middle view and 0.5 ms to the close one, and the wide view stays within the spread of its runs. The labels and icons now give their boxes to the names, and that cost no more than the spread. The Production layer's wide view is still about 1 ms over the target, and one run of the default wide view was 0.2 ms over it, with one frame of 70 ms.

This table was measured before territory, coins and marks got the look of a match. One run of each map at Default on December 13, 2026 stayed within 1.3 ms of it, and the highest 99th percentile was 12.8 ms.

**The visual pass.** On December 14, 2026 `measure=` timed the four views of a six-seat global match and a two-seat Western Europe match, three runs each, run in turn on the same machine and window with no other Godot running. The first two columns compare the place names off and on. The last column is the finished pass, after the national border was put over the territory border and the anchor's outline was thinned, measured later the same way with the names on. Each value is the median 99th percentile of three runs:

| Map | View | Names off | Names on | Finished |
|---|---|---|---|---|
| Global | Wide | 17.0 ms | 18.2 ms | 16.3 ms |
| Global | Middle | 20.2 ms | 16.0 ms | 15.9 ms |
| Global | Close | 14.7 ms | 15.6 ms | 14.0 ms |
| Global | Closest | 8.2 ms | 8.1 ms | 7.6 ms |
| Western Europe | Wide | 12.0 ms | 11.6 ms | 11.6 ms |
| Western Europe | Middle | 14.3 ms | 13.8 ms | 13.9 ms |
| Western Europe | Close | 10.0 ms | 9.8 ms | 9.8 ms |
| Western Europe | Closest | 13.0 ms | 12.7 ms | 13.0 ms |

The names add under 1 ms to the average of every view. These are matches, not the bare map: six sides' marks and lines are drawn, which is why the global wide and middle views are near the 16.7 ms target with the names off as well. The three runs of a view differ by up to 10 ms when other programs disturb one of them, which explains most of the spread between the columns. The finished pass meets the target in every view, though one run in three of the global wide and middle views was 17.2 ms. Measured in turn with it, the build before the last changes was within 0.8 ms of it in every view.

An earlier version of the names had a 99th percentile of 24 to 27 ms at the global closest view. The engine builds a label's mesh again each time the label's offset or colors are set, even to an equal value, and the offsets of names that stay put differ by rounding each time the camera moves. The layer now sets them only when they changed (a quarter of a screen pixel for the offset), which brought that view back to 8 ms. Drawing the letters of the city names once while loading, a longer wait between workings-out and a smaller budget of new labels for each frame did not help.

The first picture of the global map took 15.2 s with the names on and 15.1 s with them off, and its working set was 1,779 and 1,757 MB. Western Europe took 8.3 and 7.9 s and 881 and 847 MB. So the names cost under 0.5 s and 35 MB, below the limits of 1 s and 300 MB.

**The G7.1 look.** On December 15, 2026 `measure=` timed the same two matches (global with six sides, Western Europe with two, seed 1, observing) with the milestone's effects off and on, three runs each, and `python -m tools.measure_busy_map` timed them with the model server and saves. The first column is the build before the milestone's effects (`effects-off=` naming all nine), the second the finished look, and the third the finished look with the ground materials left out beyond 60 percent of the map's largest camera distance (`MapLookBands.MaterialsOn`). Each value is the median 99th percentile of three runs, with the average in brackets:

| Map | View | No effects | Finished look | Materials band (global only) |
|---|---|---|---|---|
| Global | Wide | 19.6 ms (15.1) | 21.5 ms (16.1) | 20.8 ms (15.9) |
| Global | Middle | 62.0 ms (15.3) | 71.5 ms (16.7) | 56.0 ms (16.4) |
| Global | Close | 13.1 ms (10.8) | 46.6 ms (12.6) | 48.1 ms (12.7) |
| Global | Closest | 12.0 ms (7.2) | 13.0 ms (9.4) | 14.7 ms (9.6) |
| Western Europe | Wide | 16.0 ms (11.0) | 15.2 ms (12.2) | |
| Western Europe | Middle | 24.5 ms (13.4) | 25.5 ms (16.0) | |
| Western Europe | Close | 12.5 ms (10.0) | 14.4 ms (11.9) | |
| Western Europe | Closest | 17.4 ms (11.7) | 24.0 ms (14.8) | |

The effects add about 1 to 2 ms to the average of every view, and the busy-map check (model calls and saves running) passes. The 99th percentiles are not reliable in this run: the three runs of a view differ by up to 80 ms (global middle was 38 to 122 ms with no effects at all, which no effect of this milestone can explain), because the machine ran other programs and the graphics card is a GTX 1060. The averages are the better evidence: the wide views of both maps stay under 17 ms on average, and the global wide view's 99th percentile of 20 to 22 ms was already 19.6 ms before the milestone's effects. The materials band saved little (about 0.2 ms of the average at the global wide view), and stays because it costs nothing in looks. The effects at the wide views are limited by their bands already: ambient occlusion and the wave and shadow work are on only at the near views. A user's machine with a newer card should have room to spare, but this one passes the 16.7 ms target on average and not at the 99th percentile on the global map's wide and middle views.

**The units and feedback look.** On December 15, 2026 `measure=` timed the same two matches (global with six sides, Western Europe with two, seed 1, observing) with every effect of the coin and feedback pass on and with `effects-off=rims,symbols,markmotion,lostcoins,routeflow,warmup`, three alternating runs each. Each value is the median 99th percentile of three runs, with the median average in brackets:

| Map | View | Effects off | Effects on |
|---|---|---|---|
| Global | Wide | 18.1 ms (14.4) | 23.1 ms (14.5) |
| Global | Middle | 36.0 ms (14.1) | 34.6 ms (14.1) |
| Global | Close | 23.7 ms (11.1) | 27.8 ms (11.0) |
| Global | Closest | 12.2 ms (8.5) | 10.8 ms (8.4) |
| Western Europe | Wide | 13.2 ms (10.7) | 17.6 ms (10.8) |
| Western Europe | Middle | 25.2 ms (14.0) | 24.2 ms (14.1) |
| Western Europe | Close | 11.9 ms (10.5) | 12.0 ms (10.8) |
| Western Europe | Closest | 34.2 ms (12.8) | 24.3 ms (12.9) |

The effects add at most 0.3 ms to the average of any view, which is inside the run-to-run noise. The 99th percentiles are not a fair comparison: they swing by 10 ms or more between runs of the same build on this machine (a GTX 1060 with other programs running), in both columns and in either direction, and the global map's wide, middle and close views were above 16.7 ms with the effects off as well. The raised symbols are switched on only at the nearer views, and the flowing lines are drawn only while a draft or a playback holds a line, so the wide views pay only for the rim and the smaller badge. The `warmup` name in these runs changed nothing, because no screen called the warm-up then.

**A recording that plays.** On December 14, 2026 `measure=` with `recording=` timed the global map while a recorded match played by itself with the animation of each turn, three runs for each recording, on the same machine and window. The fog-on recording started on turn 10, where the animations into turns 11 and 12 hold 62 and 104 sight lines, and the fog-off one on turn 1. The table gives the lowest and the highest value of the three runs.

| Recording | View | Frames | Average | 99th percentile | Worst frame |
|---|---|---|---|---|---|
| Fog on, from turn 10 | Wide | 366 to 369 | 13.6 to 13.7 ms | 15.4 to 16.5 ms | 18.5 to 19.4 ms |
| Fog on, from turn 10 | Middle | 453 to 458 | 10.9 to 11.1 ms | 13.1 to 13.6 ms | 20.7 to 26.2 ms |
| Fog on, from turn 10 | Close | 574 to 579 | 8.6 to 8.7 ms | 10.5 to 12.1 ms | 17.0 to 21.5 ms |
| Fog off, from turn 1 | Wide | 360 to 362 | 13.8 to 13.9 ms | 22.3 to 24.5 ms | 34.2 to 36.3 ms |
| Fog off, from turn 1 | Middle | 456 | 11.0 ms | 12.3 to 12.8 ms | 24.9 to 34.2 ms |
| Fog off, from turn 1 | Close | 581 to 584 | 8.6 ms | 9.6 to 10.0 ms | 10.0 to 10.7 ms |

No frame took 100 ms or more. The fog-off recording's wide view is still above the 16.7 ms target, because about four of its 360 frames are slow ones at a turn's start or end, where a new board is drawn. Nearly all of the average is the drawing of the map.

G7.1 timed the steps of a new board on the committed sample recordings (a replay of `fog-off` from turn 1 averaged 19 to 22 ms with every effect on and 19 ms with every effect off at the wide view, on a busier machine than the table above, so the two are not comparable). The costly steps were the first picture's units (about 250 ms once), the infrastructure glyphs (80 to 200 ms when a turn changed many of them, as at the restart of the replay), the marks (about 80 ms at the restart) and the urban blocks (20 to 60 ms). `InfraLayer` now makes again only the glyphs of the hexes that changed and drops the close view's disks only when the marks changed, which took an ordinary turn's step from 8 to 17 ms down to about 5 ms. `MarkLayer` now also rebuilds only the columns whose ticks changed. Three runs on the same recording, with every effect on, gave a wide-view 99th percentile of 24 to 27 ms, an average of 15.6 to 15.7 ms and a worst frame of 38 to 46 ms, and the same build without the marks change gave 24 to 25 ms, so the marks change is too small to show in the 99th percentile. The earlier 61 to 75 ms came from a busier machine. The target of 16.7 ms is still not reached at the wide view, where the replay's restart and the view's first frames remain. Each view's first frame at the closest view takes about 100 ms whichever effect is switched off (hints, blocks, waves, occlusion or shadows), so it comes from the units' and detail layers' first build, which is a one-time cost per view and is left as it is.

G7.2 timed the steps of a new board at the closest view on Western Europe with two sides. The first board's units took about 200 ms once (the pool's nodes and materials), its input, infrastructure and urban blocks 70 to 90 ms each, and every later turn change costs about 15 to 50 ms in the infrastructure glyphs and 15 to 35 ms in the blocks, marks and detail layers, which is the source of the closest view's slow frames.

The client makes the piece pool, its meshes and materials, the lost pieces' pools and the spark bursts while the loading screen, or the still picture of a start on the preloaded global map, covers the map (`MatchMap.WarmUp`, which a played match and a recording call right after the map is built, for Neutral and every seat up to the map's most sides, with `UnitLayer.WarmUp`, `WreckLayer.WarmUp` and `WarmPool`, switched off by `effects-off=warmup`). The runs that timed it were taken before any screen called it, so they compared the same work twice and say nothing about the warm-up: three alternating runs on Western Europe gave a closest-view worst frame of 92 to 116 ms and 15 to 152 ms, two on the global map 17 to 20 ms and 17 to 19 ms, and a start time of 9 to 15 s and 9 to 11 s. Once it was called, three alternating runs each way on Western Europe (two sides, seed 1, observing) gave, with the warm-up and without it, a closest-view worst frame of 82 to 121 ms and 83 to 132 ms, a 99th percentile of 27 to 40 ms and 18 to 23 ms, an average of 12.6 to 13.1 ms and 12.6 to 12.8 ms, and a start time of 8.5 to 9.5 s and 8.9 to 9.5 s. The difference is inside the noise in both directions. These runs time each view after 60 frames, so they cannot see the first view's frame that the warm-up moves behind the loading screen, and the warm-up is kept because it costs no measurable start time. The slow frames of the closest view are the per-turn board changes, and they were left as they are, because every fix that remained would defer coins, marks or borders.

The city fill was measured on the development machine (GTX 1060) on December 30, 2026. Blocks stand in about nine in ten of the clear street squares of every urban cell, which is 19,222 blocks on Western Europe and 6,576 on the global map (before the fill, 5,112 and 2,667, and before the street grid, 2,866 and 1,718). A lost city leaves a heap for each block, and the streets have 187 and 264 patches. `tools.measure_busy_map` draws the map proof, which has no city blocks, and its worst frame stayed under 20 ms. Observed matches (four sides, seed 1, three or more runs) had frames of about 250 to 450 ms when a turn changed the board, at the middle view, with the fill, without it, with the blocks switched off, and on the build before the street grid (250 to 500 ms), so the blocks do not cause them. Working set, static memory and video memory stayed within 5% of the build before the fill, and a battle's worst frame was 40 ms. The street spacing and the fill share were therefore left as they were.

The owner then asked for wider buildings that cover about nine in ten of the drawn squares, so the streets cover only the squares where a block may stand and the spacing went from 0.5 to 0.54 of the cell spacing. Western Europe has 16,219 blocks on 18,046 squares (89.9%) and the global map 5,581 on 6,161 (90.6%), against 19,222 on 32,713 (58.8%) and 6,576 on 16,697 (39.4%). One run each of the observed match on both maps (four sides, seed 1) gave frames and memory within the noise of the build before: the middle view still has the 222 to 409 ms frames of a turn change, and the working set was 2,556 MB on the global map and 1,147 MB on Western Europe.

Four rules keep the playback's own work near 0.25 ms per frame:

- `PlaybackScript` gives the same piles again while no resting unit changes.
- `UnitLayer` leaves pieces alone whose picture is unchanged.
- A turn's lines are built ahead, one per frame.
- An animation does not draw its start board again when it looks like the one on the map (`MapBoard.LooksLike`).

The playback's motion is split in the same way, with the curves in the presentation project and the nodes in the client:

- **Arcs.** Flight lines and flying pieces follow `FlightArc`: `Raise` lifts the parts of a route into a parabola over its chord, `HeightAt` gives the piece's lift on its leg, and `PlaybackUnit.Flies` (carried by `MoverGroup`) says which movers fly. Order lines get `Flows` and `Arcs` from `OrderLines` and `HoverRoutes`, and `order_line.gdshader` draws a flowing band on solid lines.
- **Marks.** The combat and loss marks (`CombatMarks`) pop in, flash and pulse from `MarkMotion`, with a glow quad at `PlaybackGlow` under each. A mark keeps its clock while it stays shown.
- **Lost pieces.** A lost unit's piece plays on as a wreck (`PlaybackWreck` from `UnitTrack.WreckAt`, curves in `WreckMotion`) in `WreckLayer`. The layer pools its pieces without a stalk or a shadow and twelve one-shot particle bursts, and quantizes the flash and the fade to tenths so the materials stay in the piece kit's cache.

Earlier measurements explain three choices:

- **The border code** costs about 1.5 to 2 ms at the close view, because it reads the four texels around each pixel.
- **The shadow distance** was 2.5 times the camera distance at first, which missed the target. Western Europe, then in Web Mercator, had a 99th percentile of 44 and 50 ms at its wide view, and a distance of 1.5 times fixed that. One run of the global map in Miller at High had 55 ms at its middle view, which three more runs at 1.5 times did not repeat.
- **The far plane** was a fixed 1,500 units before it followed the view. The frame times did not change with it. One battle run had 16.6 ms at its close view then, with one frame at 33 ms, and no run since has repeated that.

Start time and memory have no target and are only reported, for December 13, 2026:

| Map | Start to first drawn map | Memory in use (working set) |
|---|---|---|
| Global | 14 to 15 seconds | About 1.85 GB |
| Western Europe | 7 to 8 seconds | About 0.8 GB |
| Eastern Europe | 9 to 10 seconds | About 1.2 GB |

For the global map, about 4 seconds are map data and 5 to 6 seconds are the surface build. A match on it uses the same memory and starts in about the same time.

**A real match.** `measure=<file>` with `match=` times the match on screen at the same three views while its turns advance by themselves. On the same machine:

| Match | Wide, 99th percentile | Middle | Close |
|---|---|---|---|
| Global, six AI sides, 4 runs | 14.5 to 14.9 ms | 12.2 to 12.7 ms | 9.8 to 10.0 ms |
| Western Europe, two AI sides, 6 runs | 10.9 to 12.6 ms | 12.9 to 14.3 ms | 11.4 to 12.2 ms, and 25.5 ms once |

Every view meets the 16.7 ms target, except one run of Western Europe's close view, which five more runs did not repeat. The slowest single frame of these ten runs took 38 ms. Earlier runs had single frames of 40 to 100 ms on the global map. Later ones did not repeat them, so their cause is not known, and other work on the machine is the likeliest one.

**Under load.** `python -m tools.measure_busy_map` measures the same three views while the client sends model calls to a server on a loopback port and saves a copy of a six-seat match file twice a second, both on the thread pool. On the GTX 1060 at 1,920 by 1,080 the worst frame of any view on the global map and Western Europe was 15.3 ms when run from the project and 12.3 ms in the exported client. The limit is 100 ms. The calls and saves do not touch Godot's main thread, which only reads their counters.

**The five map effects.** On December 31, 2026, with Godot 4.8, `measure=` timed a loaded 40-turn match on the global map (six sides) and one on Western Europe (four sides) at 1,920 by 1,080, in two sessions. The five effects are the border glow, dimming, front lines, seasonal light and miniature look.

- **First session, in the afternoon:** three runs of each match with the effects on and three with `effects-off=glow,dimming,frontlines,season,miniature`, in turn. A virtual machine and a screen recorder were running.
- **Second session, in the evening:** three runs of each match with the effects on, as they are now. Between the sessions the blur's largest radius was halved, the front lines became steady and half as wide, and the street grid moved above the blur. What else was running then was not noted.

The owner allows a looser target on this older machine than the one above: a 99th percentile of about 20 to 25 ms at the global map's wide view, with no visible stutter. Each value is the median 99th percentile of three runs, with the median average in brackets:

| Map | View | Off, first session | On, first session | On as now, second session |
|---|---|---|---|---|
| Global | Wide | 34.3 ms (22.2) | 31.1 ms (22.2) | 27.7 ms (20.8) |
| Global | Middle | 21.8 ms (17.7) | 22.1 ms (18.6) | 20.5 ms (17.9) |
| Global | Close | 22.3 ms (17.9) | 24.4 ms (18.8) | 20.0 ms (18.0) |
| Global | Closest | 15.4 ms (11.9) | 16.7 ms (12.9) | 13.9 ms (12.1) |
| Western Europe | Wide | 21.5 ms (15.4) | 21.3 ms (15.6) | 18.7 ms (15.2) |
| Western Europe | Middle | 22.6 ms (18.2) | 22.3 ms (19.0) | 21.3 ms (18.8) |
| Western Europe | Close | 24.5 ms (14.9) | 20.5 ms (15.4) | 19.0 ms (14.9) |
| Western Europe | Closest | 16.2 ms (10.6) | 14.9 ms (11.5) | 12.7 ms (10.8) |

- **The cost of the effects** is the difference between the two columns of the first session: at most 1.0 ms on the average of any view. Of the five, the miniature look cost the most, up to 1.4 ms of average at a tilted view when it was measured alone, before its radius was halved.
- **The sessions are not comparable with each other,** because other programs load this machine differently from hour to hour. The second had no runs with the effects off, so it doesn't show what the three changes saved.
- **The street grid's move** was timed in the second session against the same build without it. It moved no median average by more than 0.4 ms.
- **The target at the global map's wide view is not met in these runs.** It was over 25 ms with the effects off as well, so they cannot say whether a quiet machine meets it.
- **Slow spells.** In the second session, one Western Europe run had a 99th percentile of 153 ms at the middle view and 69 ms at the close view, and another had 43 ms at the closest. The other runs did not repeat them, and their cause is not known.

### What Stays Out of the Core

Elevation is presentation only. Rugged and mountain cells still come from the terrain packs, which the rules read. `AgentWars.Core` never loads a heightmap, and a dedicated host doesn't need the elevation packs.

---

## AI Layer

The hybrid AI is ported as it ships in the reference: pre-computation, a briefing (natural language, Markdown tables, attention flags and the ASCII hex map), event-driven or every-turn consultation, read tools during the consult, one JSON order envelope per reply, standing orders between consults, operations, postures, campaigns, messages, stances, agreements and propaganda.

All of it is built, with the tactical battles (G3.7), whose prompts, tools and talk are described in [ai-commander-prompts/tactical-prompt.md](ai-commander-prompts/tactical-prompt.md). [hybrid-ai.md](hybrid-ai.md) says how a model leads a seat, [ai-tools.md](ai-tools.md) describes the tools, [ai-commander-prompts/README.md](ai-commander-prompts/README.md) the prompts, and [commander-messages.md](commander-messages.md) the messages, stances, agreements and the talk round.

Two things change with multiplayer:

- **The host pays.** Every AI seat's model is called from the host with that seat's key, wherever the human players are.
- **Messages are between any two seats.** The reference's rule that an AI commander's messages and prompts name "the player" becomes "a human seat," of which there may be several ([multiplayer-v1.md](multiplayer-v1.md)). The new wording is used only in a match with more than one human. With one human or none, prompts and briefings keep the reference's exact text, so they can be compared with the recordings.

---

## Verification Against the Reference

The reference build supplies data, not code.

- **Recorded turns.** The reference writes everything a turn needs when `AGENT_WARS_RECORD_FULL_DETAIL` is on. The flag is off by default, so only matches recorded with it count as reference matches (G0.1). There are two, both global matches that have no end, one with fog off and one with fog on, and `reference/recordings/` holds extracts of them. The table below lists what each turn holds, and the reference's `doc/match-recording.md` at tag `v3.10.3` defines each event.
- **Rules and whole turns exported from the reference.** `reference/strategic-rules/` holds the moves, routes, production passes and three scripted matches that the running reference produced. `TurnParityTests` plays the three matches turn by turn and compares the whole state after each one.
- **Combat turns exported from the reference.** `reference/combat-rules/` holds 60 crowded single turns, 15 cases of automatic fire and 18 of weather, because the recordings have no human seat, no regional map and no strike on an airport or seaport.
- **Sealift exported from the reference.** `reference/sealift-rules/` holds 30 single turns with cargo, 540 cargo slot edits, 15 preparations of Neutral's transports and 1,419 landing hexes, because no other turn holds a boarding order.
- **Talks exported from the reference.** `reference/talk-rules/` holds four scripted matches with 36 talk steps, 98 talks and 106 consultations. The tests replay the steps, and compare every talk prompt and consultation character by character, with what each reply does to the messages, stances and agreements. Several humans and many sides have no golden data, so `ManySidesDiplomacyTests`, `SeveralHumansTalkTests` and `ManySidesMessageTests` build them.
- **AI consultations exported from the reference.** `reference/ai-rules/` holds four scripted matches with 140 consultations. The tests compare every prompt character by character, every tool answer, what each reply does to the state and the orders it builds, and whole turns with the AI's operations.
- **Matches with battles exported from the reference.** `reference/battle-match/` holds three whole matches of AI commanders, one with a human, with 13 tactical battles between their turns. The tests play them through, as described below.
- **Draws compared in order.** `ReplayedTurnTests` compares the port's combat draws with the reference's. If the port draws at a different point than the reference did, the test fails there, which exposes a step-order bug.
- **Maps and starts are compared with the reference itself.** `reference/scenarios/` holds the 24 maps that the reference loads and the 35 matches that it starts, exported by running its engine. `ScenarioParityTests` loads each map and starts each recorded match, and compares the units, their birth fields and the control hex by hex. It covers the start, not a turn.
- **Exact comparison.** Movement, control, production, casualties, infrastructure and briefing text are compared exactly.
- **Invariants.** Unit caps, casualty order, infrastructure permanence and cargo loss at sea are also tested as invariants.
- **Ported tests.** The reference's main and shared tests are ported with the code they cover, where they test behavior. Tests that check TypeScript source text are not ported.

### Limits of the Whole-Turn Comparison

Every turn that the port is compared on agrees with the reference: the turns of the three exported matches, the 60 exported combat turns, the 30 exported sealift turns, the 27 turns of the two recorded matches, and the matches with AI commanders, with and without battles. The few exceptions are listed with their reasons under **Known Mismatches** in [parity-gate.md](parity-gate.md). These comparisons prove less than a whole match played side by side would.

**What is compared:**

- **Every combat draw.** `ReplayedTurnTests` resolves the combat of the 87 combat turns and compares every combat and head-on draw, every die, and the losses, in order.
- **A recorded turn, whole.** `RecordedTurnTests` starts each turn from the recorded state, orders, hire orders and intel, and runs it from missiles to the intel refresh. Units, control, rubble, fortifications, queues, credits, knockouts and intel must end as recorded.
- **An exported combat turn, whole.** `ExportedTurnTests` does the same through the public entry, with cargo and unit origins. These turns have one human seat and one or two AI seats on three maps, with fog off.
- **An exported sealift turn, whole.** `ExportedSealiftTurnTests` plays 30 turns with boarding orders, moves of units aboard, loaded Neutral transports and the plan checks of each kind of seat, and compares the kept moves, the cargo and every table. The same files also compare 540 slot edits, 1,419 landing hexes and 15 preparations of Neutral. These turns have one human seat and one or two AI seats on three maps, with fog and bonuses off, and each stands alone. No exported turn holds a human boarding order, because the reference's human cannot give one.
- **A match with battles, played through.** `BattleMatchPlayedThroughTests` plays the three matches with battles from the opening state. Each step starts from the state the port left, with the exported replies, talk results, orders, draws and beats fed in file order, and each is compared on every table. The script's meeting of units on a hex is applied by the test. It found the clearing of combat marks after a consultation that follows a beat, tactical notes that a new battle must clear, and the talk inside a battle that must not touch agreements or limit notes.

**What they do not prove:**

- **Each recorded turn stands alone.** A recorded turn starts from the recorded state, not from the port's result of the turn before, so this is not a whole recorded match played by the port.
- **The fights that went to a battle.** In 21 of the 27 recorded turns, one hex was left to a tactical battle. `RecordedTurnTests` and `ReplayedTurnTests` resolve those turns through the pause before melee and `StrategicTurn.Finish`, with that hex passed in, check that it is one of the melee candidates, and the port leaves its melee and siege out. `RecordedBattleTurnTests` joins 20 of the recorded battles with their turns: the hexes the units left in the turn before equal the `strategicPreviousHexes` of the battle's start for every unit that moved in it by a move, a ferry or a sealift (a unit that an aircraft dropped is left out, because the reference does not write its hex either, and its recorded entry is older), and the units, the rubble and the infrastructure of the hexes the battle damaged that the port's battle leaves equal what the recording resolves the next turn from. The battle itself is played from the recorded start with the recorded drafts, not from the port's own turn, and a battle after the last recorded turn is not compared.
- **How orders come about.** Recorded turns use the reference's final orders, so they do not test the port's order checks, the merge, or a seat's automatic fire. The order tests, the 30 sealift turns and 15 exported cases of automatic fire do.
- **Some inputs come from the reference.** Hire orders are fed in the order that the reference placed them, because the port sorts them by seat and number. The exported turns do not hold the unit number counters, so the test takes those from the units formed.
- **AI operations.** The recorded turns replay the tick after the turn on the operations and standing orders that the recording held before it, and the operations that the recording shows as new are launched as the engine launched them, because the campaigns, postures and agreements of the recorded matches are not in the extract and the engine's own choice of what to launch cannot be repeated. The 27 turns hold 49 operations in their muster, 63 in transit, 2 in their assault and 3 returning, and every operation ends in the phase, landing hex, units and ships that the recording holds, with the cargo equal. The exported turns of the commander matches repeat the engine's own launches, and match every table that a turn changes, the cargo and the standing orders included.
- **The draws of production, payroll and hires.** Only their results are compared, such as which cells are fortified. A different draw with the same result would not be noticed.
- **Report texts.** The reference data holds none, so only the port's own tests check `TurnReport` and its combat report.
- **The turns of recorded marches.** Recorded routes are compared by their hexes only. The exported weather cases check how weather changes the number of turns.

**Several human seats, and five or six sides.** The reference cannot play these, so there are no results to compare with. `CrowdedTurnTests` plays random crowded turns with fog on: six seats on the global map, five on Northern America and three in the Caribbean, human and AI in turn, with every kind of order and many bad rows. It checks what must hold in any turn:

- Every unit stands on the map once, and every passenger is with a living carrier of its own side.
- The order of the seats and of their rows changes nothing, except the order of one seat's boarding rows.
- No carrier holds more than its slots.
- A refusal and a ship's route are the same when everything hidden from the seat is taken away.
- A report names no enemy loss that the seat could not know of.

These checks do not show that a fight between five sides ends as the rules say. The rule tests of each step do that for the cases they cover.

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
- A Godot script id check. **Built:** `AgentWars.Guardrails.Tests/Projects` fails when a tracked C# script of `AgentWars.Godot` has no tracked `.cs.uid` file beside it.
- A Godot collection check. **Built:** `AgentWars.Guardrails.Tests/Godot` fails when the client makes a `Godot.Collections` array or dictionary, under its own name or an alias, without `using var`. A binding such as `ArrayMesh.AddSurfaceFromArrays` reads only the collection's native handle, so a garbage collection during the call could free it while Godot copies it, which crashed the client while it drew a map.
- A line ending check. **Built:** `AgentWars.Guardrails.Tests/TextFiles` reads the git index and fails when a tracked text file is stored with a carriage return, which can make git store it as binary. The vendored notices under `licenses/` and the generated data under `data/` keep their own bytes.
- GitHub Actions that build and test every pull request on Windows and Linux. **Built:** `.github/workflows/checks.yml` builds the solution, runs every test project, verifies the map packs and runs the Python tests of `tools/`. `global.json` fixes the .NET SDK version, so it and a developer's machine apply the same analyzer rules. It does not run the Godot load check.
- A workflow check. **Built:** `AgentWars.Guardrails.Tests/Workflows` reads every file in `.github/workflows` with a small text reader. It requires top-level permissions, allows only the triggers `pull_request`, `push`, `workflow_dispatch`, `merge_group` and `schedule`, forbids local reusable workflows, and fails when a workflow that a pull request or merge queue can start mentions secrets or holds a write permission. It reads the word `secrets` in any case, and also a `${{ }}` expression that names it inside a `#` line, because a `#` line in a `run: |` block is script that GitHub expands. A workflow that reads secrets must do so only in jobs of the `release` environment and may not be started by a pull request.
- The coding rules in `.cursor/rules/`, adapted from the reference and extended with Godot 4.8 C# rules. These are in place.
