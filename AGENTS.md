# Agent Instructions

Guidance for coding agents working in this repository.

Coding rules live in `.cursor/rules/`. Cursor applies them automatically; other agents should read each `.mdc` file there and follow it.

`CLAUDE.md` imports this file and every rule file for Claude Code. When you add, rename, or remove a rule file, update that import list in the same change.

## The Project

This repository is a Godot 4.8 .NET port, in C#, of the Electron game Agent Wars. The solution exists with a host that plays the real match. The map packs and their loader, the pipelines, hex geometry, terrain cover rules, the match state with its opening units, the home loss, knockout and win rules, movement, standing orders, fog of war, control, production, fortifications, credits and mercenaries are ported, and the host plays them for human and AI seats. Combat, air power and weather are ported too. Step losses, a rule of the port that is on by default for a new match, let units take more than one hit, with repair in a city and weather attrition, and the client shows a damaged unit's strength, marks its damage and cracks its piece. Battle sub-units take step losses in the same way, with cracks, marks and odds that count the hits they have left. Each unit keeps a service record with a rank, a rule of the port, which the unit tip shows. Cargo orders and Neutral's transports are ported too. The AI's prompts, tools, replies and consultation loop are ported, and a model can lead an AI seat when the console names one and the environment holds a key, or when the player gives the side a key and a model on the new-game screen. No automated test calls a real model. Messages, stances and agreements are ported too: players and AI commanders write to each other, model-led commanders talk before their orders, and they make agreements within limits that the host seat can change. The Godot client shows what the commanders say, and players write to other sides from its chat panel. Tactical battles are ported too, with the talks and truces inside them: the host plays them for human and AI seats, and a model can lead an AI party. An observer of a match between AI sides watches the battles that the host offers on the same tilted map, with a battle header, the force bar, each beat's dice and a result, when the new-game screen or the console turns AI-only battles on. A player fights a battle from the list that Ready offers or from a marker on a contested hex, with every kind of order, its cargo edits, the hex tips, a report of each beat and a summary at the end, and the game then presses Ready for the player. A match with a human seat offers those battles by default, and the game menu's Offer tactical battles switches the list off; a new game on the new-game screen starts with AI-only battles on Default, and a match started with `match=` and `observe=on` turns them on only with `ai-only-battles=`. The host writes every match it hosts to a file, with a history of each step, and loads one: the console's `--load` and the client's `load=` open a saved match and play it on, with a seat turned over to the AI or given back, and the client keeps the newest five automatic saves. The multiplayer lobby also opens a saved match. The game menu's Save game… copies the running match to a file, and Load game…, on the game menu and the new-game screen, opens a saved match in solo play from a list of the newest ones or with Browse…, and a file that Save game… wrote always as a copy. The host player of a match between computers loads one from the game menu too, which ends that match for everyone and opens the saved match in a new lobby. The title screen offers Continue, the newest unfinished saved match, and Load game. P and the game menu's Playback… step back through one history of the running match's turns and battle beats, as the seat saw them, with every side for an observer, also from inside a battle, and replay a finished match with its battles from its file on the computer that hosted it.

The Godot client opens on a splash screen while it loads the global map, then on a title screen, leads from it to a new-game screen, and plays a match in its own process. It draws the map as raised terrain from the seat's view, with territory borders, unit pieces, marks and a minimap, and the coastline, national and state borders, roads, railways and place and city names. A human can give every kind of order, and loads and lands units from the stack callout, sets build queues on the map and hires mercenaries there. Each resolved turn is summed up in a toast and in the Reports tab. The console's Orders, Reports and Command tabs are built, with the commanders' cards and activity log on Command, and its Build and Forces tabs list every build queue and unit of the seat, and its Players tab lists the people of a match between computers and is shown disabled in solo play. The minimap has its tabs, a legend and the weather, tech and production layers. Hovering a hex shows its facts, and the Settings dialog holds the match's options, the player's own settings for this computer, among them the map palette, reduced motion and each of the map's visual effects, which apply at once, and an About tab with the version, the map data credits and the log folder. Slow machine work, such as loading a map, shows a progress bar or a spinner where it happens. What the AI commanders say shows in a window and is kept in Reports, and the host records every side's statistics each turn.

People play one match together over a network: one hosts and opens the lobby, the others join by address, and every seat is a peer, whether a person or an AI commander plays it. The host's New match brings the same people back to a lobby after a match. The charts dialog, on the C key, shows them as line charts with the AI commanders' stances, agreements and postures turn by turn. Each resolved turn plays back with its dice, and an all-AI match can be observed. A finished match shows its result on the new-game screen, with every side's place, status, commander and cost. Scripted commanders play the AI seats that have no model or key, and a side that has both is led by its model.

The interface follows the reference's, and each element document in `doc/ux/` lists what still differs and why. The map has terrain hints that stand taller toward the middle of a region, with evergreen trees outside the tropics and deciduous trees between them, and urban blocks, with stepped tops in dense cities, a street grid under them and pulsing lights on the tall ones, and heaps of rubble on lost cities, which a battle's map shows too and which the map draws merged as the view pulls back, ground materials, shallow water with a glint and waves, softer shadows with ambient occlusion and a faint haze, rain, snow and heat on the map, with a cloud deck, falling rain and snow and a heat shimmer at the closest views, and a camera that glides.

Territory borders glow in their side's color, explored hexes out of sight are darker, a neon front line marks where opposing units stand side by side, the light follows the season and a tilted view is blurred like a miniature, the last three in battles too. Units stand as hovering game pieces and production figures on build panels, marks and lost pieces move, and flights, strikes and missiles arc.

The client also opens recordings of the Electron game and replays them, turns and battle beats in one timeline, on the same map, with the sight lines, the charts and the result of a finished match. It cannot continue an Electron match.

The client also keeps a proof of the 3D map, which draws any of the 24 maps with sample units and can open a battle on one hex.

The rules and the sections below mostly describe the target. When a rule names a project, tool, or type that does not exist, create it only when your task calls for it.

The design rules in [doc/architecture-v1.md](doc/architecture-v1.md) do not bend. Read them before you write any code:

- `AgentWars.Core` never references Godot. Neither do `AgentWars.Host` and `AgentWars.Presentation`.
- One host owns the game state. Only the host changes it, rolls dice, calls models, and writes the database.
- Every seat is a peer, human or AI. Never assume a single human seat, and never add an equivalent of the reference's `HUMAN_SEAT_ID`.
- A client receives only what its seat may see, and the host validates every client request.
- The Godot project is presentation and input. It holds no rules.

One more rule binds everything that a player sees: **the interface matches the reference's.** It reproduces the look, feel, visual language and features of the Electron game, adapted only for the 3D map and Godot. The user's own decisions come first, then the reference, and the mockups decide only what the reference does not have. List every remaining difference with its reason, or ask. Read **The Interface Matches the Reference** in [doc/ux-specification.md](doc/ux-specification.md) before you design, build or review a screen.

## The Reference Build

The reference is the Electron game at tag `v3.10.3` of [michael-kitchin/agent-wars](https://github.com/michael-kitchin/agent-wars/tree/v3.10.3). A local clone usually sits beside this repository at `../agent-wars-public`. Its working tree may be newer than the tag, so read files at the tag, for example `git -C ../agent-wars-public show v3.10.3:doc/hybrid-ai.md`.

Golden data exported from the reference is in `reference/`, including its loaded maps and starting positions, the strategic rules exported from the running reference, and extracts of two recorded matches. [reference/README.md](reference/README.md) describes the formats.

The reference is read-only from here. Never edit it as part of work in this repository. It was first authority on rules and mechanics until the core passed its parity gate on December 19, 2026, and the C# engine is now ([doc/parity-gate.md](doc/parity-gate.md)). It stays the target that parity checks and recordings compare with.

The raw data behind the map packs is on the owner's machine in `F:\Data`. When a task needs a different resolution or mix of fields, look there before you download or approximate anything. Read **Raw Source Data** in [doc/architecture-v1.md](doc/architecture-v1.md) first: the folder is read-only, builds and tests must not depend on it, and some of it must not be used.

When you port behavior:

- Read the reference document first, then the reference code to settle ambiguity. When the code shows a document here is wrong, correct the document.
- Keep the behavior the same as the reference's. The core passed its parity gate on December 19, 2026 ([doc/parity-gate.md](doc/parity-gate.md)), so a rule change or a prompt change is allowed now, on purpose, each in its own change with its documents and tests. The 16 bugs that the port had copied from the reference are fixed ([doc/combat-rules-v4.md](doc/combat-rules-v4.md), **Reference Bugs Fixed in the Port**).
- For a screen or a map mark, take layout, icons, colors, type and wording from the reference's code (`src/renderer` and `static/`), and compare the result with the Electron game side by side.
- Don't copy a bug you find in the reference, and don't fix it on the side either. Report it, list it under **Open Reference Bugs** in [doc/combat-rules-v4.md](doc/combat-rules-v4.md), and ask the user. The exception is a small, tested fix of a place where an AI side plans with something it can't see, which the user allows without asking: make it in its own change, log it and report it. A fix is a rule change on purpose, so it needs its own tests, and a parity test that compares the corrected rule with the reference gives the reference's old input back or lists the differences ([doc/parity-gate.md](doc/parity-gate.md), Corrected Rules).
- Draw every random number through the host's random number interface, in the same order as the reference. Never use `Random.Shared` or Godot's random functions for game outcomes.
- Use `CultureInfo.InvariantCulture` and `\n` line endings for any text a model, a save file, or a parity test reads. Compare strings with `StringComparison.Ordinal`.
- Match the reference's rounding and iteration order. `Math.Round` in C# rounds halves to even by default, while JavaScript's `Math.round` rounds them toward positive infinity. JavaScript's `Map` and `Set` keep insertion order, while the order of a C# `Dictionary` or `HashSet` is not guaranteed.

## Building and Testing

Run these from the repository root:

- **Targeted checks:** `dotnet build`, with no warnings, and `dotnet test` on the test project for the code you changed.
- **All automated tests:** `dotnet test` on the whole solution, which covers the unit, ported, parity, and H3 golden tests, plus every guardrail check the repository has by then. [doc/architecture-v1.md](doc/architecture-v1.md) lists the planned ones.
- **The Godot client:** when your work changes `AgentWars.Godot`, run the project before you finish and check its output for errors. When a skill splits the work into stages, do this in its full-test stage. A clean build does not prove that a scene loads.

### Pull Request Checks

`.github/workflows/checks.yml` runs on every pull request, on Windows and Linux, and on every push to `main` that changes more than documents (Markdown files, `doc/`, `.spec/`, the issue forms and the license), so `main` has a status of its own. A newer push to the same pull request cancels a run still going; a push to `main` never does. It builds `AgentWars.slnx`, runs every test project in it (the guardrail checks and the `TwoProcess` tests included), verifies the map packs, and runs the unit tests of `tools/tests` and the five pipelines.

It needs no model key, no Godot program and no raw map sources. It does not run the Godot load check, so run that by hand when you change `AgentWars.Godot`.

A guardrail check keeps secrets out of every workflow that a pull request can start. The command `python -m tools.godot_download` downloads about 1 GiB and is meant for the release workflow, so a machine that already has Godot does not need it.

`.github/workflows/release.yml` is not a pull request check. It builds the Windows, Linux and macOS downloads on a `v*` tag, or by hand, and keeps each as its own workflow artifact (`AgentWars-windows`, `AgentWars-linux`, `AgentWars-macos`) for 14 days. A second job, `linux-clean-check`, unpacks the Linux download in a clean Ubuntu container and plays a short match. Started by hand on `main` with `draft_release`, a third job, `draft-release`, runs once both pass: it attaches the downloads that `release_platforms` names, with their `SHA256SUMS.txt`, to a draft GitHub release `v<version>` on the built commit, with `doc/release-notes/v<version>.md` as its body, and is the only job with a write permission (`contents: write`, through the run's own token). A tag push never drafts. It signs nothing and publishes nothing: publishing a draft needs the owner's explicit approval each time. [doc/releasing.md](doc/releasing.md) is the whole release procedure, which an agent can run up to publishing. The actions are pinned to full commit ids, and [doc/release-checklist.md](doc/release-checklist.md) says how to update one and lists the owner's own steps.

A new test project or check must work on both systems: build paths with `Path.Combine`, match file name case exactly, and do not compare text that holds `\r\n`.

### .NET SDK Version

`global.json` fixes the .NET SDK to the 10.0.1xx versions, starting at 10.0.102, on every machine and in the pull request checks. Newer SDKs add analyzer rules, and this repository treats their warnings as errors. Raise the version on purpose, in its own change, and fix what the new rules report.

### Commands

The port's solution is `AgentWars.slnx`. The disposable Godot toy in `learning/HexToy/` has its own solution. Run these from the repository root in PowerShell, starting with the first line, because a shell started before `GODOT_PATH` was set does not see it:

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
dotnet build
dotnet test AgentWars.Core.Tests
dotnet test AgentWars.Presentation.Tests
dotnet test AgentWars.Guardrails.Tests
dotnet test AgentWars.Host.Tests --filter "Category!=TwoProcess"
dotnet run --project AgentWars.Host -- local --seats human,ai --map western_europe --matches <temporary folder> --logs <temporary folder>
dotnet build learning/HexToy/HexToy.slnx
dotnet test learning/HexToy/HexToy.Logic.Tests
& $env:GODOT_PATH --headless --path learning/HexToy/HexToy.Client --import
& $env:GODOT_PATH --headless --path AgentWars.Godot --import
python tools/check_scene.py
python -m tools.export_client --clean --maps global,western_europe
python -m tools.export_client --platform linux --maps none --clean
python -m tools.export_client --platform macos --maps none --clean
python -m tools.release_package --untagged <commit sha> --output <folder>
python -m unittest tools.tests.test_release_package tools.tests.test_release_archive
# Sets the version in every file that holds it, or prints it (doc/releasing.md):
python -m tools.set_version <version>
python -m tools.set_version --show
python -m unittest tools.tests.test_set_version
python -m tools.release_package --untagged <commit sha> --platform linux --output <folder>
python -m unittest tools.tests.test_export_client tools.tests.test_export_platforms
python -m tools.clean_machine linux --download <archive or export folder> [--name-prefix aw-clean-] [--keep-image] [--picture]
python -m tools.clean_machine windows --download <archive or export folder>
python -m unittest tools.tests.test_clean_machine
python -m unittest tools.tests.test_dedicated_host_guide
python -m tools.history_scan
python -m unittest tools.tests.test_history_scan tools.tests.test_history_scan_kinds
python -m unittest tools.tests.test_godot_download
python -m tools.godot_download --dest <empty folder outside the repository>
python -m tools.chimes.build --check
python -m unittest tools.tests.test_chimes
python -m tools.measure_busy_map
python -m tools.measure_busy_map --program dist/windows/AgentWars.exe
python -m unittest tools.tests.test_measure_busy_map
python -m tools.play_matrix ai
python -m tools.play_matrix humans
python -m tools.play_matrix figures <match file> [<match file> ...]
python -m unittest tools.tests.test_play_matrix
# Counts the time and tokens of the port by milestone from saved gh pull request data and Claude Code transcripts, and writes doc/data/effort-*.csv (tools/effort_stats/README.md):
python -m tools.effort_stats --prs <prs.json> --transcripts <folder> [--transcripts <folder>] [--reference-transcripts <folder>] --categories doc/data/effort-categories.csv [--first-commit <UTC time>] [--leave-out <branch>] --output doc/data
python -m unittest tools.tests.test_effort_stats
# Draws the README's time and token charts into doc/media. Needs matplotlib, which the PR checks never install:
python -m pip install -r tools/doc_charts/requirements.txt -c tools/pipeline-constraints.txt
python -m tools.doc_charts --data doc/data --output doc/media
python -m unittest tools.tests.test_doc_charts
# Makes the pictures of the README and the guide with the client's docshot option. Needs GODOT_PATH, and the scratch folder must be outside the repository (tools/doc_shots/README.md):
python -m tools.doc_shots --scratch <folder> [--only <file>[,<file>]] [--output <folder>] [--list]
python -m unittest tools.tests.test_doc_shots tools.tests.test_doc_media
python -m unittest tools.tests.test_check_scene
python learning/HexToy/check_scene.py
python -m tools.generated_packs verify
python -m pip install -r tools/basemap_pipeline/requirements.txt -c tools/pipeline-constraints.txt
python -m unittest discover -s tools/tests -t . -p "test_*.py"
foreach ($name in 'terrain','weather','regional','basemap','naming') { python -m unittest discover -s "tools/${name}_pipeline/tests" -t . -p "test_*.py" }
# Needed only when the codes in the map packs or the reference tag change. Rebuilds the flag picture and its index:
python -m tools.flag_atlas.build --reference ../agent-wars-public
```

Tests in the `TwoProcess` category start the host program as separate operating system processes. They are slow, so targeted runs leave them out with the filter above, and a full run of the solution includes them.

Build before every import, load check or scene edit, because Godot runs the last built assembly. Godot exits with code 0 even when a script fails, so both `check_scene.py` scripts read its output instead.

Tests that also fail on `main` are listed in [doc/known-test-failures.md](doc/known-test-failures.md), the known test failures list for this repository. Compare a failure with it before you look for its cause, and add a failure that `main` also has, with its symptom and date.

When a check cannot run, such as when Godot is not installed, say so in your summary. Do not report it as passed.

When you add a project, script, or check, add its command to this section.

### Reference Data

`reference/scenarios/` holds the reference's loaded maps and starting positions, and the parity tests read it. You only need to write it again when the reference tag changes. Run `node export-scenarios.cjs <output folder>` in a compiled copy of the reference at `v3.10.3`, with Node 24, and compare the hashes in the new `manifest.json` with the committed one. [reference/README.md](reference/README.md) has the steps to make the copy. The reference clone itself is only read.

`reference/strategic-rules/` holds the movement, route, production and whole-turn results of the running reference. Write it again the same way, with `node export-strategic-rules.cjs <output folder>` in the same compiled copy. It takes about six minutes. `reference/combat-rules/` holds crowded single turns, automatic fire and weather: run `node export-combat.cjs <output folder>` in the same copy, which takes about 12 minutes. `reference/sealift-rules/` holds boarding, cargo slot edits, landing hexes and Neutral transports: run `node export-sealift.cjs <output folder>` in the same copy, which takes about four minutes. `reference/ai-rules/` holds what AI commanders are told and answer in four scripted matches: run `node export-ai.cjs <output folder>` in the same copy, with `TEMP` and `TMP` set to a new folder, which takes about four minutes. `reference/talk-rules/` holds what AI commanders say to each other and agree on in four scripted matches: run `node export-talk.cjs <output folder>` in the same copy, with `TEMP` and `TMP` set to a new folder, which takes about two minutes. `reference/battle-rules/` holds tactical battles: run `node export-battles.cjs <output folder>` in the same copy, with `TEMP` and `TMP` set to a new folder, which takes about 35 minutes. `reference/battle-ai/` holds what AI commanders are told, answer and say inside tactical battles in four scripted battles: run `node export-battle-ai.cjs <output folder>` in the same copy, with `TEMP` and `TMP` set to a new folder, which takes about one minute. `reference/battle-match/` holds whole matches with tactical battles between their turns: run `node export-battle-match.cjs <output folder>` in the same copy, with `battle-match-support.cjs` copied in beside it and `TEMP` and `TMP` set to a new folder, which takes about three minutes.

`reference/recordings/` holds extracts of two recorded matches. Copy the recorded `.agentwars` files into a scratch folder first, and run `node extract-recorded-turns.cjs <output folder> <name>=<copy> ...` with Node 24 on the copies. The extractor reads no prompt, reply or message, and the matches themselves are never committed. `reference/recordings/operations/` holds their operations: run `node extract-recorded-operations.cjs <output folder> <name>=<copy> ...` the same way. `reference/recordings/combat/` holds their combat facts: run `node extract-recorded-combat.cjs <output folder> <name>=<copy> ...` the same way. `reference/recordings/agreements/` holds their agreement facts, with no message, term or reason: run `node extract-recorded-agreements.cjs <output folder> <name>=<copy> ...` the same way. `reference/recordings/replay/` holds what the replay of a recording reads, cut to game facts: run `node extract-recorded-replay.cjs <output folder> <name>=<copy> ...` the same way. It refuses to write any text that is not a game fact, and `node extract-recorded-replay.cjs --self-check` tests that rule. `reference/recordings/battles/` holds their tactical battles, cut to game facts: run `node extract-recorded-battles.cjs <output folder> <name>=<copy> ...` the same way. It reads no consultation, view or message, refuses any other text, and `node extract-recorded-battles.cjs --self-check` tests those rules.

### Map Packs

A fresh clone holds only the zipped map packs in `data/generated/`. Nothing builds or tests against extracted JSON. Run `python -m tools.generated_packs` with one of these:

- `unpack` extracts the eight global packs, and `unpack --region ID` a region's ten.
- `zip FILE...` or `zip --region ID` rebuilds zips from extracted JSON and updates `SHA256SUMS`.
- `verify` checks every pack against `SHA256SUMS`.

### Playing a Match in the Client

Start the client from its title screen, or skip the title and new-game screens with `match=`:

```powershell
& $env:GODOT_PATH --path AgentWars.Godot -- match=western_europe sides=3
& $env:GODOT_PATH --path AgentWars.Godot -- match=western_europe sides=4 observe=on
```

Seat 1 is the human unless `observe=on` makes every seat AI and the client only watches. A human double-clicks to move, gives orders from the selection panel, and presses Ready. An observer picks View as, presses Ready once every commander is ready, or ticks "Start the next turn when every commander is ready".

A match started with `match=` plays Deathmatch with no turn limit, so it runs until one side is left or the window is closed. On the new-game screen, Game Options can choose most city hexes at a turn limit instead. On the development machine Western Europe takes about 8 seconds from start to the first picture, and the global map with six sides about 15 seconds. The match file goes to the folder of `matches=`, or to the default folder described below.

To fight a tactical battle, play a match with a human seat, where they are on by default. Either press Ready and pick a hex from the Tactical Battles list, or zoom in and click the magnifier on a hex that holds your units and those of exactly one other side. In the battle, give orders as on the world map, press Ready for each beat, and leave with Exit Battle. The game menu's Offer tactical battles switches the list off, and `battles=off` leaves battles out of the match.

To watch a tactical battle, observe a match between AI sides with AI-only battles on. On the new-game screen, tick Observe only; AI-only battles in Game Options starts on Default, and None switches them off. From the command line, add the launch options described under Running the Map:

```powershell
& $env:GODOT_PATH --path AgentWars.Godot -- match=western_europe sides=4 observe=on ai-only-battles=balanced matches=$SCRATCH/matches
```

The host offers an AI-only battle only on a hex that holds the units of exactly two AI sides and no other owner, so a hex where Neutral or a third side also stands resolves on the world map. The scripted commanders bring two sides onto one hex rarely, so a match can play many turns before its first battle, or have none. Tick "Start the next turn when every commander is ready" to let the turns pass by themselves. With `screenshot=` the client gives up at turn 40 and exits with 1, so a picture of a battle may need another `seed=`.

### Running the Map

With no options, or with only `sides`, `observe`, `seed` or `matches`, the Godot client opens on the title screen, whose New game button leads to the new-game screen. A splash shows first, only on a start that opens the title screen, and `docshot=splash-screen` takes its picture. `screenshot=` with `sides=` or `observe=` and no map option saves the new-game screen at once. The new-game screen lists the maps whose packs and elevation packs are installed. Start loads the map, starts a match in the same process with the first human seat and, for the rest, the models the player chose or scripted commanders, and shows the map when the first view arrives. Cancel on the loading screen goes back to the new-game screen with its choices kept.

```powershell
& $env:GODOT_PATH --path AgentWars.Godot -- match=western_europe sides=3 seed=1 matches=$SCRATCH/matches screenshot=$SCRATCH/start.png
```

`match=<map>` skips the screen and starts at once with the first free homes. The other match options are:

- `sides=<2 to 6>`, which is 2 when left out. A number that the map does not take is a problem.
- `observe=on|off` and `seed=<number>`.
- `matches=<folder>`, where the match file goes.
- `ai-only-battles=none|balanced|unbalanced|random` and `beat-limit=20|30|40|50|100|unlimited`, the console's values, which turn on the tactical battles between AI seats that an observer watches in the client. A `match=` start has none unless `ai-only-battles=` names a mode, although the new-game screen starts on Default. They apply to this match only and need `match=` and `observe=on`, and `beat-limit` needs a mode other than `none`. A bad value is a problem and is ignored. Both clash with `recording=` and `load=`, and the mode with `measure=`. With `screenshot=` the client starts turns by itself and takes the picture when the first battle has played one beat and waits for the next, and it exits with 1 when turn 40 comes without one.
- `battles=on|off`, which says whether a player may fight battles in this match. A match with a human seat has them on by default. `off` leaves out the Fight or Ignore list and the markers. It applies to this match only and leaves the remembered "Offer tactical battles" setting alone.
  - It needs `match=`. With `recording=`, `load=` or `observe=on` it is a problem and is ignored, and so is a bad value.
  - `measure=` always turns battles off, so `battles=on` with it is a problem and is ignored.
  - An unattended run that presses Ready by itself would stop at the list, so pass `battles=off` or `measure=`.
- `models=<address>`, a loopback `http` address of a model server on this machine. The model list and every side that a model leads call it in place of OpenRouter, so a test can play a model-led match with a made-up key. It works on the new-game screen too. Any other address, a sign-in in it, or another scheme is a problem and is ignored.

`match` also works with `screenshot`, `measure`, `view`, `look`, `turn` and `relief` from the table below, and is a problem together with `map`, `select`, `battle`, `busy` or `weather`. `screenshot` then waits for the first view.

`load=<file>` plays on from a match file at once, on its own map and with the stored seats and commanders ([doc/save-files.md](doc/save-files.md)). Put a path with spaces in quotes. Planning stays off until the player presses Start, and the console opens on the Command tab, where Start is, unless the match is finished. A saved match that `host=on load=` opens starts with planning off too.

- `ai-seats=2,3` hands those human seats to the AI, and `human-seats=2` gives a seat back that a person held. The client plays one human seat, so `ai-seats=` must name every active human seat but one, a check the client makes before it loads the map, or the multiplayer lobby (`host=on`), where other people take those seats.
- `full-detail=on|off` (off by default, for `match=`, `load=` and the new-game screen) keeps every prompt, reply and random draw in the match file, with the warning that the host option has.
- `matches`, `models`, `screenshot`, `measure`, `view`, `look`, `turn` and `relief` work with `load=`. `match`, `map`, `select`, `battle`, `busy`, `weather`, `sides`, `observe`, `seed`, `ai-only-battles` and `battles` are a problem together with it and are ignored, and `recording=` wins. With `measure=` the client answers every battle offer with Ignore.
- A file in the matches folder goes on writing to itself, and any other file is copied there first. The client keeps the newest five automatic saves in `autosaves` inside the matches folder.

`join=<host name or address[:port]>` signs in to a game that another computer hosts and lands in its lobby, as the title screen's Join multiplayer does. `player=<name>` is the name to sign in with. The password comes only from the environment variable `AGENT_WARS_MATCH_PASSWORD`, and a `password=` option is refused without being echoed. A sign-in uses the token of a recent game of the same address, so it rejoins a kept seat. Every option that starts or opens another match (`match`, `map`, `select`, `battle`, `busy`, `weather`, `recording`, `load`, `ai-seats`, `human-seats`, `sides`, `observe`, `seed`, `full-detail`, `ai-only-battles`, `beat-limit`, `battles`) is a problem together with it and is ignored. `matches`, `models`, `screenshot`, `measure`, `view`, `look`, `turn` and `relief` still work. Try it only against a host on this machine, such as a `dedicated` host whose settings file says `"listen": "this-computer"` (the default).

`host=on` opens the multiplayer lobby of a match that this game hosts, as the title screen's Host multiplayer does, on the first installed map with three seats. The door stays shut until the player presses Open to players. `network=this-computer` makes that door listen on this computer only, and every trial on the development machine uses it.

- `host=on` clashes with the options that start or open another match, as `join=` does, except `load=`. `full-detail=` applies to the matches that the lobby starts, with the warning that the host option has.
- `host=on` with `load=` opens the saved match in the host's lobby at once, with no dialog and the host player at the first human seat. `ai-seats=` and `human-seats=` apply there, as they do for a solo load, and are a problem and ignored with `host=on` when `load=` is not given. The lobby of a saved match hands a human seat to the AI from the seat's drop-down (Give to AI), and its Load saved match button's dialog asks who sits where.
- `screenshot=` with `host=on` takes its picture when the match that the lobby starts has been drawn, so a lobby that nobody starts leaves it waiting, and it exits with 1 when the lobby could not be opened, as for a saved match that is damaged or on a map that is not installed.

`recording=<file>` opens a recording of the Electron game at once, as the new-game screen's "Watch a recording…" button does through the system's file dialog ([doc/ux/replay-panel.md](doc/ux/replay-panel.md)). Put a path with spaces in quotes. A recording is a person's own data, so no message, log line or problem text holds its path.

- `recording-turn=<number>` opens it on that turn's step. Without it, or when the recording has no such turn, it opens on the last step.
- `screenshot`, `measure`, `view`, `look`, `turn` and `relief` work with it, and `turn` stays the camera's rotation. `screenshot` waits for the first step's picture, which for a battle's beat is the battle's scene, and exits with 1 when the recording is refused.
- `match`, `map`, `select`, `battle`, `busy`, `weather`, `sides`, `observe`, `seed`, `matches`, `full-detail`, `load`, `ai-seats`, `human-seats`, `ai-only-battles` and `battles` are a problem together with it and are ignored.
- `measure` times the replay while it plays by itself. It starts on the first step, or on the step of `recording-turn=`, and starts again from there after the last one.

`AgentWars.Core.Tests` writes sample recordings from the committed extract when `AGENT_WARS_SAMPLE_RECORDINGS` names a folder. They include a finished match, one without a winner and several files that are refused:

```powershell
$env:AGENT_WARS_SAMPLE_RECORDINGS = "$SCRATCH/samples"
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~SampleRecordingTests"
& $env:GODOT_PATH --path AgentWars.Godot -- recording=$SCRATCH/samples/fog-on.agentwars recording-turn=5 view=middle screenshot=$SCRATCH/turn5.png
```

To check the reader against whole recordings of your own, copy them into a scratch folder and run `WholeRecordingTests` with the copies named in two variables. A variable that is not set skips its recording. The test reads every turn of each copy and never prints a prompt, a reply, a message or a path:

```powershell
$env:AGENT_WARS_RECORDING_FOG_OFF = "$SCRATCH/copies/fog-off.agentwars"
$env:AGENT_WARS_RECORDING_FOG_ON = "$SCRATCH/copies/fog-on.agentwars"
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~WholeRecordingTests"
```

`AgentWars.Host.Tests` writes sample match files for trials of battles between people when `AGENT_WARS_SAMPLE_BATTLES` names a folder, and skips that test otherwise. Each file starts in April with two sides on one hex of Western Europe, a month with no snow on that hex. The `two-humans-…` files have three human seats, two of which fight, so a solo load of one needs `ai-seats=` with two seats, such as `ai-seats=2,3`. The `battle-history` and `battle-history-finished` files are instead matches that were played through a session, for trials of playback: one human seat, turns with a battle picked after Ready and battles from markers, and either an open battle or a result. Load one with `load=` alone. Open one with `load=` and `host=on`:

```powershell
$env:AGENT_WARS_SAMPLE_BATTLES = "$SCRATCH/battles"
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~SampleBattleMatchTests"
& $env:GODOT_PATH --path AgentWars.Godot -- host=on load=$SCRATCH/battles/two-humans-seen.sqlite network=this-computer matches=$SCRATCH/matches
```

`AgentWars.Host.Tests` also writes `world-orders.sqlite` for the documentation pictures when `AGENT_WARS_SAMPLE_ORDERS` names a folder, and skips that test otherwise (`SampleOrderMatchTests`). It is a Western Europe match with fog of war off, where seat 1 is a person and stands beside a ship with two infantry, an armor unit next to an enemy infantry unit, and a missile with an enemy four hexes away. `python -m tools.doc_shots` makes it and opens it with `load=`.

`AgentWars.Host.Tests` also writes `unit-service.sqlite` for the documentation pictures when `AGENT_WARS_SAMPLE_SERVICE` names a folder, and skips that test otherwise (`SampleServiceMatchTests`). It is turn 30 of a Western Europe match in January with fog of war off, step losses on and every bonus at Default, where seat 1 is a person and has armor units that have lost steps, an Old Guard armor unit, a Veteran mercenary air unit and armor units in snow, and its seed makes the next turn damage, repair and wear down units of seat 1. `python -m tools.doc_shots` makes it and opens it with `load=`.

`AgentWars.Host.Tests` also writes `build-forty.sqlite` for the `buildtime=` option when `AGENT_WARS_SAMPLE_BUILDS` names a folder, and skips that test otherwise (`SampleBuildMatchTests`). It is a global match with fog of war off, where seat 1 is a person and controls 40 urban hexes, each with a queue of two infantry, and only some of them can build armor:

```powershell
$env:AGENT_WARS_SAMPLE_BUILDS = "$SCRATCH/builds"
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~SampleBuildMatchTests"
& $env:GODOT_PATH --resolution 1920x1080 --path AgentWars.Godot -- load=$SCRATCH/builds/build-forty.sqlite matches=$SCRATCH/matches buildtime=$SCRATCH/build-time.json
```

Without a match option, the client opens the map proof, which draws the global map or a region as raised terrain. It reads the elevation packs in `data/generated/elevation`, which a fresh clone already has. Run it from the repository root after `dotnet build`, in PowerShell with `GODOT_PATH` set:

```powershell
& $env:GODOT_PATH --path AgentWars.Godot -- map=western_europe view=close look=831f9dfffffffff
```

Everything after `--` is an option as `name=value`:

| Option | Value |
|---|---|
| `map` | Any map ID of the catalog, such as `global` (the default) or `western_europe` |
| `relief` | `off`, `default` or `high` |
| `view` | `wide` (the default), `middle`, `close` or `closest`, the camera's nearest distance, where the detail view shows. With `match=`, `wide` gives the match's own opening view |
| `look`, `select`, `battle` | An H3 cell to look at, to select, or to open a battle on |
| `turn` | The camera's rotation in degrees |
| `screenshot` | A file. Saves a picture and quits. It needs a window, and exits with 1 when the map, battle or recording cannot be loaded. With `load=` it waits for the scene of an open battle |
| `measure` | A file. Measures four views (wide, middle, close and closest) at 1,920 by 1,080, writes JSON and quits. It also works with `match=`: the match's turns advance by themselves while it is measured, and the JSON names the match, its sides and whether it observed. With `load=` it says `loaded: true`. With `recording=` it times the replay as it plays, and the JSON says `recording: true`. When nothing could be measured it still exits with 0, so read `refusal` in the file |
| `models` | A loopback `http` address. The model list and every model-led seat call this server on this machine and not the real service. Any other address is a problem and is ignored. It works with `match=` and on the new-game screen |
| `busy` | A loopback `http` address, with `measure`. Runs model calls against a model server on this machine and saves a match file while the views are measured, and adds the finished calls, saves and failures of each view to the JSON. Any other address, or no `measure`, is a problem and is ignored |
| `buildtime` | A file, with `load=`. Times a build edit of many hexes: once the loaded match is drawn and every AI seat is ready, it opens the Build tab, and five times presses Select All and then Edit Selected. It writes JSON with each run's time from the press, and from the first edit, to the frame after the last view, the edits and requests sent, the views shown and skipped, and both medians, and quits with 0. It needs a window. A run that hangs for 120 seconds, a wait of 300 seconds, or a match with no build hex ends it with a `refusal` in the file and exit code 1. With `screenshot=` it presses Select All once more and saves a picture of the Build tab's footer. A match that fails to load leaves the window on the error, so run it with a time limit. It clashes with `match`, `map`, `select`, `battle`, `busy`, `weather`, `measure`, `recording`, `join`, `host`, `panel` and `docshot`, which is a problem and is ignored. It answers every battle offer with Ignore. Run it with a scratch `APPDATA` and `LOCALAPPDATA` |
| `palette` | A map palette by name: `fewer` (the default), `classic` (the colors before the default changed), `calm`, `standard`, `topographic`, `nautical` or `night`. It colors the ground, sea, lines, hints, names, haze and hex grid for this run and wins over the Map palette setting of Settings, so whole palettes can be compared in pictures. A later pick of the Map palette row of Settings applies at once and replaces it, and a change of another preference does not. It goes with every other option and changes no screen. An unknown name is a problem and is ignored |
| `effects-off` | A comma-separated list of the map's visual effects to switch off: `hints`, `blocks` (urban blocks and rubble), `glow` (the glow along territory borders), `shallow`, `glint`, `waves`, `shadows`, `season` (the tint of the light with the date), `ssao`, `materials`, `dimming` (the darker look of hexes out of sight), `haze`, `markmotion`, `lostcoins`, `frontlines` (the neon lines between opposing units), `routeflow`, `clouds`, `precipitation`, `shimmer`, `miniature` (the blur of a tilted view), `smoke` (the smoke over rubble and the cinders on its heaps) and `warmup`. For measuring each effect against the same build. It wins over the MAP EFFECTS rows of Settings for the run, and those rows show such an effect Off and locked. It goes with every other option and changes no screen. An unknown name is a problem and is ignored |
| `weather` | `rain`, `snow`, `heat` or `mixed`. The map proof paints that weather, or a mixed pattern around the look, for pictures of the weather effects, and shows every hex explored so that the effects show in full. With `battle=` the battle takes it, and `mixed` paints rain |
| `panel` | A picture tool that opens a named dialog for `screenshot=` to save, and needs it: `settings-computer`, `settings-about`, `settings-match`, `game-options`, `commander`, `lobby-options` or `load-seats`, in any case. The five panels over the new-game screen (every name but `settings-match` and `lobby-options`) show that screen with `screenshot=` alone, with no `sides=`. `settings-match` needs `match=` or `load=`, `lobby-options` needs `host=on`, and a name clashes with the options that start another screen (`match`, `load`, `recording`, `join`, `host` and the map proof's options, as each name allows), which is a problem and is ignored. `load-seats` shows three fixed sample seats. `lobby-options` scrolls the network lobby's setup column, presses its Edit game options button and waits for that Game Options popover, so the picture waits for the dialog and no longer for a match, unlike the `host=on` note above. Run it with a scratch `APPDATA` and `LOCALAPPDATA` |
| `docshot` | A picture tool for the README and the how-to-play guide, like `panel`: it stages a named state of the client for `screenshot=` and needs it. The names are in the catalog of `AgentWars.Presentation/Map/DocShots.cs`. Each name needs the option of its context: none for the title-screen, splash-screen, new-game and token shots, `host=on` for `network-lobby`, `load=` for a loaded match, `match=` for a started match and `recording=` for a recording. A name that lacks its option is a problem and is ignored. It makes the window borderless at the size of `--resolution`, and writes `<screenshot>.json` beside the picture with the crop rectangle `{"crop": [x, y, w, h], "window": [w, h]}` (`null` for a whole window). A name clashes with `panel`, `measure`, `busy`, `map`, `select`, `battle`, `weather` and `join`, and with `host`, `match`, `load` and `recording` except the one it needs, which is a problem and is ignored. `view`, `look`, `turn` and `relief` stay allowed. `python -m tools.doc_shots` runs it for every picture. Run it with a scratch `APPDATA` and `LOCALAPPDATA` |

Drag pans, the wheel zooms, Q and E turn, Home resets and a click selects a hex. Escape closes a battle opened with `battle=`. The global map takes about 15 seconds from start to first picture.

`python -m tools.measure_busy_map` measures the global map and Western Europe while a model server of its own, on a loopback port, answers calls and the client saves a match file. It fails when a view has a frame over 100 ms, or no finished call or save. It needs a window, and `--program` runs an exported client.

To export the client with its data, run `python -m tools.export_client --clean`. It copies the packs of the global map and Western Europe next to the program, with the border and place name packs and the road and railway pack of each map, with the license, the notices and the fonts' license, and proves that it draws a picture. `--platform windows|linux|macos` (default `windows`) picks the preset and the default folder, `dist/<platform>`. Linux and macOS are exported and checked, and the program is not started on a Windows machine: the export check reads the names inside Godot's macOS zip, the app is `Agent Wars.app` with one data folder for each architecture, and a Godot that stays idle after it printed that the export is done, with no change in the export folder for a minute, is stopped, and its output and files are still checked. `--maps` takes a comma separated list of other map IDs, or `none`, which fails the program's own start check because the program finds no map. `--maps all` copies all 24 maps. The packs of all 24 maps add about 560 MiB. `python -m tools.release_package` exports the client with all 24 maps, checks the folder for every required file, forbidden file and damaged pack, and writes one archive for each platform (`--platform windows|linux|macos|all`, default all): a zip of about 621 MiB for Windows, a `.tar.gz` of about 611 MiB for Linux and a zip with the app of about 678 MiB for macOS, with one `SHA256SUMS.txt`. It needs `--tag v<project version>` or `--untagged <commit sha>`, so that no download is unnamed. `python -m tools.clean_machine linux --download <archive or export folder>` unpacks a Linux download in a plain `ubuntu:24.04` Docker container that installs only the packages of `LINUX_PACKAGES` (the README lists the same ones), starts the client headless and plays a two-turn match against the dedicated host and a joiner. It needs Docker, starts a container named `aw-clean-` and eight hexadecimal characters that it removes, and removes the Ubuntu image only when this run pulled it. `--picture` also draws a picture with a virtual display and a software Vulkan driver. `python -m tools.clean_machine windows --download <archive or export folder>` does the same on this machine with a scratch profile and no .NET on the path, which is not a clean machine. `python -m tools.history_scan` reads the whole history, commit messages and annotated tag messages included, for keys, private files and personal data, and prints each finding by commit, path and kind only. It reads personal patterns from `.history-scan-personal.txt` at the repository root, or from the file that `AGENT_WARS_PERSONAL_PATTERNS_FILE` names, and that file's contents must never be committed. The tool refuses a tracked personal file. Reviewed exceptions go in `tools/history_scan/allowed.tsv`, one tab-separated line each: the kind, a path glob, the reason, and optionally the commits the entry is limited to.

### Playing a Match

To play a ten-turn match in one process, with one scripted player for each human seat:

```powershell
dotnet run --project AgentWars.Host -- local --seats human,ai,human --map western_europe
```

The options:

- `--map` is a map ID and defaults to `global`, which takes a few seconds to load. The global map takes two to six seats. Each region has its own maximum, from three to six ([doc/multiplayer-v1.md](doc/multiplayer-v1.md), How Many Sides).
- `--data` names the folder of the map packs, and defaults to the nearest `data/generated` with a `SHA256SUMS` file above the program's folder, which is the repository's committed packs in a checkout and the packs beside the program in a download. The loader reads the committed zips, so there is nothing to unpack.
- `--turns` and `--seed` set the length and the seed.
- `--ai-models`, `--ai-efforts`, `--ai-sorts` and `--ai-doctrines` give one entry for each AI seat, or one entry for all of them, and `--consult` is `events` (the default) or `every-turn`. A model is an OpenRouter ID such as `openai/gpt-4o`, and `scripted` keeps a scripted commander. Efforts are `default` or a reasoning effort, sorts are `throughput`, `price` or `latency`, and doctrines are `aggressive`, `balanced`, `cautious` or `random`. A seat led by a model gets a random doctrine unless one is given. They work in `local` and `host` mode.
- `--stand-in-model <model id>` with `--stand-in-effort`, `--stand-in-sort` and `--stand-in-doctrine` (for `host`, and for a `host --load`) sets up the stand-in commander that the host seat may choose for a player who dropped, when the match is set to ask the host. Its key is read only from `AGENT_WARS_STAND_IN_KEY`, and the key of the AI seats is never used for it. Without a model the answer "stand-in" is refused. A seat is handed over at the next planning phase, or at once when it is in a battle. The other players cannot read the stand-in's notes, stances, postures and agreement records until the match ends, and the seat's own player reads its notes and agreements after coming back. No automated test calls a real model.
- `--ai-messages on|off` (on by default) says whether AI commanders talk to each other and make agreements. `--agreements` is one allowance for every kind of agreement (`off`, `exclusive`, `limited` (the default) or `unlimited`), or a list such as `non_aggression=exclusive,joint_action=off` where the kinds it does not name keep the default. `--knocked-out-messages on|off` and `--reveal-direct on|off` (both off by default) let a knocked-out human write to other humans, and reveal the direct messages between humans after the match. A bad value, an unknown or repeated kind, or any of them with `join` exits with 2 and the usage line. The host seat, the first human seat, can change AI messages and the allowances during a match. The scripted players write a Public line and a direct message to the next side on every third turn, and the host logs the eight options at the start and the number of messages, stances and agreements after each turn, never a text.
- `--turn-timer off|2|3|5|10|15` (default `off`), `--player-drops standing-orders|ask-host`, `--pause-on-disconnect any|all-human` and `--knocked-out-see own|every-side` set the options for matches with several people, for `local` and `host`. A load and `join` refuse them, and a bad value exits with 2 and the usage line. They are stored in the match file, and the host seat can change the first three during a match. [doc/multiplayer-v1.md](doc/multiplayer-v1.md) says what each one does.
- `--ai-only-battles none|balanced|unbalanced|random` (default `none`), `--beat-limit 20|30|40|50|100|unlimited` (default 30) and `--battles off|human-vs-ai|every` (default `off`) set the tactical battle options. With the first on, an all-AI match with no observer fights the offered battle on its own, as scripted seats that hold their beats, and the host logs the battle id, hex, beats and end reason after each. A bad value, or any of them with `join`, exits with 2 and the usage line. The host seat can change them during a match. `--human-beat-limit 20|30|40|50|100|unlimited` (default `50`) sets how many beats a battle between two humans may last, and nothing else ends it but a wiped side or the exit of either player. The host seat can change them during a match. The Godot client sets its own values: a match with a human seat offers that player battles against AI sides and Neutral, an observed match from the new-game screen has AI-only battles on Default unless it chooses None, and one started with `match=` has none unless `ai-only-battles=` turns them on. To let the console play them:

  ```powershell
  dotnet run --project AgentWars.Host -- local --seats ai,ai,ai --map western_europe --ai-only-battles balanced --matches $SCRATCH/m --logs $SCRATCH/logs
  ```
- The key for the models is read only from the environment variable `AGENT_WARS_OPENROUTER_KEY`, and only when `--ai-models` names a model. A missing or empty key exits with 2 and the usage line, and the key is never logged or saved. With no model option, nothing reads a key or calls a model. Tests play models only against a server on this machine.

- `dedicated --settings <file.json> [--load <match file>] [--data <pack folder>] [--matches <folder>] [--logs <folder>] [--log-level info]` runs a hosted game with no window and no player ([doc/multiplayer-v1.md](doc/multiplayer-v1.md), Dedicated Hosts; sample in [doc/samples/dedicated-host.json](doc/samples/dedicated-host.json)). It waits in a lobby for players who join with the game's `join` and for the player in control to start the match, and exits with 0 when the match ends. Keys and the password come only from `AGENT_WARS_OPENROUTER_KEY`, `AGENT_WARS_STAND_IN_KEY` and `AGENT_WARS_MATCH_PASSWORD`, and a settings file that holds a secret is refused. The file's `consult` and `full-detail` work as `--consult` and `--full-detail` do for `host`, with the warning that full detail has. A bad file exits with 2 and the place in it, and a stop signal exits with 1 after the goodbyes.
- `--load <file>` plays on from a match file ([doc/save-files.md](doc/save-files.md)). It is refused together with `--seats`, `--map`, `--seed`, `--ai-doctrines`, `--sight-cues`, `--step-losses` and every message, agreement and battle option, because the file holds them. `--turns`, `--data`, `--matches`, `--logs`, `--port`, `--log-level`, `--ai-models`, `--ai-efforts`, `--ai-sorts`, `--consult` and `--full-detail` stay allowed. `--ai-seats 2,3` hands those human seats to the AI, and `--human-seats 2` gives a seat back that a person held. Without `--load`, both are refused. The key is read only when a model would lead a seat. A bad option or file ends with exit code 2 and one sentence.
- `--sight-cues on|off` (on by default) is the match option of the sight cue lines that an observer sees, and it needs fog of war. `--step-losses on|off` (on by default) makes units take more than one hit to destroy, and a bad value exits with 2 and the usage line. `--full-detail on|off` (off by default) is described below.
- **Full detail** is off by default. When it is on, the match file also holds every prompt that was sent to a model, every reply, and every random draw. The file grows much larger and holds everything that every commander was told, so share it only with people who may read all of it. A key is never stored.

The scripted players march infantry toward hexes they do not hold and keep one hex building. They also fire, strike and launch missiles.

It logs one `seatN finished 10 turns` line for each human seat and then `Match finished after 10 turns`. It exits with 0 on success, 1 on a failure or Ctrl+C, and 2 with the usage line for bad options, an unknown map, a missing pack folder, packs that cannot be read or more seats than the map takes. A match file that cannot be loaded also exits with 2, after its sentence and the usage line.

Every other end is one line and exit code 1:

- A port that is in use, or that the system refuses, is one sentence, such as `Port 47800 is already in use on this computer. Choose another port.`, and no match file is made.
- Ctrl+C or a stop signal logs `The match was cancelled` with no stack.
- A fault that was already logged with its stack, such as a match that a fault ended, adds `The program stops because of the fault logged above`.
- Any other failure is logged once, with its stack, as `The match failed`.

`local` and `host` also write the match to a SQLite file and log `Match database: <path>`. `--turns` ends the run and not the match: the file keeps the open state of the next turn (and any battle that had started), so a later load can play on, and only a match that its own victory rule ended is stored as finished. The folder is `AgentWars/matches` under the local application data folder, or the folder of `--matches <folder>`. A joiner writes no file. Tests and checks must pass `--matches` with a temporary folder, so they leave nothing in the default one.

`local`, `host` and `dedicated` also write their log to a file, `host-<UTC time>-<process id>.log`, in `AgentWars/logs` under the local application data folder, or in the folder of `--logs <folder>`, and print its path after the header line. Each line has the local time and shows the home folder as `~`. The newest five files stay. When the file cannot be written, the log goes to the console only. A joiner writes no file. Tests and checks must pass `--logs` with a temporary folder too.

To play across two processes on this machine, start the host in one terminal and a joiner in another. The host plays the first human seat itself, and either process may start first because the joiner retries for 30 seconds:

```powershell
dotnet run --project AgentWars.Host -- host --seats human,human --map western_europe --port 47800
dotnet run --project AgentWars.Host -- join --seat 2 --port 47800
```

The host logs `Listening on port N` (`--port 0` picks a free port), and the joiner logs `seat2 finished 10 turns`. The joiner needs no map option: the first view names the map, and it loads that map from its own `--data` folder. The listener accepts connections from this machine only unless the host is told `--listen network`, and only a client that signs in reaches the match. Both processes talk inside TLS, with a certificate that the host makes for each run, and there is no way to turn that off. A password is set only through the environment variable `AGENT_WARS_MATCH_PASSWORD`, for the host and for each joiner, because other programs can read a command line. `host` takes `--listen this-computer|network` (default `this-computer`, and a host that listens on every network with no password logs the warning about it), and `join` takes `--address <host name or address[:port]>` (default this computer, with `--port` for an address with no port). A joiner that is refused exits with 1 after one sentence, such as `The password is wrong.` `join` signs in through `RemoteConnection`: against a host in its lobby (a `dedicated` host) it takes the seat, asks for the home with the seat's number and asks once to start the match when it is in control and the lobby could start, without confirming an empty human seat, so a start that needs that confirmation is refused and not asked again, and against a running match it claims the seat as before.

### Godot Setup

The Godot work uses the 4.8 .NET (mono) release, even when a newer one exists. Install it like this:

- Download `Godot_v4.8-stable_mono_win64.zip` and `SHA512-SUMS.txt` from the `4.8-stable` release of the Godot GitHub repository.
- Compare the zip's SHA-512 sum with its line in the sums file before you unpack it. Stop if they differ.
- Unpack it outside the repository, then set the user environment variable `GODOT_PATH` to the **console** program (`..._console.exe`), because that is the one that returns its output.
- Check the install: `& $env:GODOT_PATH --version` prints a value that starts with `4.8.stable.mono`.

`python -m tools.export_client`, which exports the client to `dist/<platform>`, also needs the export templates. Install them once:

- Download `Godot_v4.8-stable_mono_export_templates.tpz` and `SHA512-SUMS.txt` from the same release, and compare the SHA-512 sum.
- Unpack the zip and move the contents of its `templates` folder to `%APPDATA%\Godot\export_templates\4.8.stable.mono`.
- Check that its `version.txt` reads `4.8.stable.mono`.

Never commit a machine path. A shell started before you set the variable does not see it, so read it again with `[Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')`.

### MCP Servers

The repository configures two Godot MCP servers in `.cursor/mcp.json` for Cursor and `.mcp.json` for Claude Code. Both read `GODOT_PATH` from the environment.

- **`godot-run`** (`@coding-solo/godot-mcp`) runs a project and returns its output and errors. Use `run_project`, wait about 20 seconds because output arrives late, then `get_debug_output` and `stop_project`.
- **`godot-scene`** (`@tugcantopaloglu/godot-mcp`) reads and edits scenes, and can drive a running game. In its compact mode it exposes `godot_catalog`, which lists operations, and `godot_call`, which runs one by name.

Both versions are pinned. Change a version on purpose, after testing the new one, and never let `npx` pick the latest. Build the C# project before `attach_script`, because it fails with "associated class could not be found" for a class that has not been built. `godot-scene` can run code in the game, so use it only on this repository, and keep `GODOT_MCP_ALLOWED_DIRS` at the repository root.

## Keep `doc/` Current

`doc/` holds the living product documentation. Before you change code, read the documents that describe the behavior you are about to change. When the change makes one of those documents wrong, update it in the same change as the code.

A design note or execution plan in `.spec` does not by itself call for a `doc/` edit. Update `doc/` when the implementation lands.

### Before You Change Code

- Start at [doc/README.md](doc/README.md). Its index gives each document's role and status, and its **Growing the Suite** table says which reference documents do not have a counterpart here yet. For those, read the reference copy.
- For projects, state ownership, threading, the protocol, and map rendering, read [doc/architecture-v1.md](doc/architecture-v1.md).
- For anything that involves seats, views, messages, or several humans, read [doc/multiplayer-v1.md](doc/multiplayer-v1.md).
- For game mechanics, read [doc/combat-rules-v4.md](doc/combat-rules-v4.md).
- For the generated map packs and what they hold, read [doc/terrain-pipeline.md](doc/terrain-pipeline.md), and the README of the pipeline in `tools/` before you regenerate one.
- For the names of projects, files and symbols, read [doc/naming-conventions.md](doc/naming-conventions.md).
- For user-visible behavior, start at [doc/ux-specification.md](doc/ux-specification.md), then read the element document it points to, here or in the reference.
- For dependencies and data, read [doc/licensing-and-data-v1.md](doc/licensing-and-data-v1.md).

### Which Side Wins a Disagreement

Follow **Which Side Wins a Disagreement** in [doc/README.md](doc/README.md). In short:

- **Mechanics:** the C# engine wins. The core passed its parity gate on December 19, 2026, and until then the reference code at `v3.10.3` won. Either way, the document gets fixed.
- **Architecture:** once code exists, the code wins over the architecture document, except on the design rules above. Code that breaks one of those is a bug.
- **UX:** the UX documents are normative for user-visible behavior. A mismatch is either a code bug or an intended behavior change, and the change that alters behavior also updates the document. The documents themselves follow the reference: one that departs from it without a reason under Known Deviations is wrong, so fix the document and the code.
- **Naming:** when an identifier disagrees with rule 14, fix the identifier.

### What to Update in the Same Change

- Every maintained document that describes a behavior, number, name, file path, or symbol you changed. Search `doc/` for the old value, symbol, and path.
- Status lines that say nothing is built yet, in `doc/`, `README.md`, and this file, when your change makes them wrong.
- References to TypeScript symbols in a mechanics document, when the C# symbol replaces them, now that the core has passed its parity gate.
- The requirement text in the affected UX document when user-visible behavior changes. Where the spec is silent or ambiguous, add an Open Question instead of guessing a requirement.
- `THIRD-PARTY-NOTICES.md` when you add, remove, or upgrade a NuGet package that ships, a vendored file, or a dataset behind generated data that ships. Create the file with the first such dependency, following [doc/licensing-and-data-v1.md](doc/licensing-and-data-v1.md). A new dataset or vendored file also needs an entry in the notices check (`AgentWars.Guardrails.Tests/Notices`), and `dotnet test AgentWars.Guardrails.Tests` fails when a shipped package has no section. Leave `LICENSE` as the unmodified MIT text.

### When Nothing Covers the Change

When a change adds a feature or mechanic that no document covers, extend the closest document or add a new one. Register a new document in the index table of [doc/README.md](doc/README.md), with a role and status. When it replaces a reference document, also update the **Growing the Suite** table and any links that point at the reference copy.

UX element documents go in `doc/ux/`, use the heading set described in [doc/ux-specification.md](doc/ux-specification.md), and get a row in its routing table.

### How to Write `doc/` Changes

Follow **How to Write `doc/` Changes** in [doc/README.md](doc/README.md).

### Before You Finish

Apply the authority rules above and update the document that should change. In your final summary, name the documents you updated, or say that you checked and none needed changes. When you cannot tell which side of a disagreement should change, say so in that summary.
