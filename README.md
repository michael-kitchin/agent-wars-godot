# Agent Wars (Godot Port)

<!-- No release badge until a release exists. Add the shields.io release badge here when the first download is published. -->
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

A turn-based grand strategy game on a real-Earth hex map, where your opponent is a large language model you choose. This is the Godot 4.7 .NET (C#) port of [Agent Wars](https://github.com/michael-kitchin/agent-wars), the Electron game. The port keeps the rules and the AI, moves the client to Godot with a 3D map, and builds multiplayer in from the ground up. Coding agents wrote the code and most of the documentation. I set the direction, wrote the prompts and coding rules, and reviewed the results.

Agent Wars is a WEGO game ("we go"), where nobody can see what the others are planning. For each turn, every side creates combat, movement, and production orders at the same time, based on a partial, subjective view of the battlefield. Once everyone is ready, the game executes the orders and determines the outcomes (think: "Axis & Allies" meets "Diplomacy", with a software referee). Any seat can be a person or an AI commander, so a match can be one person against models, friends against each other over a network, or models against models while you watch.

**[Play It](#play-it) · [Why This Exists](#why-this-exists) · [Why I'm Sharing This](#why-im-sharing-this) · [What's Inside](#whats-inside) · [How It Was Built](#how-it-was-built) · [Architecture](#architecture) · [Install](#install) · [Reporting and Building](#reporting-and-building) · [Status](#status) · [License](#license)**

![A four-side match over Western Europe, observed from the first turn.](https://github.com/michael-kitchin/agent-wars-godot/raw/main/doc/media/match-opener.png)

*Four scripted commanders at the start of an observed match over Western Europe, as the game's own screenshot tool saw it. A match video will come with the first release.*

## Why This Exists

<!-- Draft in the owner's voice: review before publishing. -->

The Electron game was my crash course in agentic development, and I said at the time that I planned to regenerate it in C#/[Godot](https://godotengine.org/) once I'd learned what I came for. This is that regeneration. I wanted to find out whether agents could carry a finished, rule-heavy game across to a different language and engine, and what it'd cost in hours and tokens (the numbers are further down).

I chose this approach because:

- The Electron game gave me something rare for a port: a complete reference to check against. I exported golden data from it (loaded maps, strategic and combat rules, recorded matches) and held the C# engine to it until the parity check passed on December 19, 2026. Since then the C# engine is the authority on the rules, and the documents follow it.
- I wanted multiplayer to be part of the design from the first line. In the Electron game it would have meant rewriting it, so every seat here is a peer of one host, human or AI. [MK: why multiplayer mattered to you.]
- I wanted to see what happens to a codebase's documentation when agents write it and tests check it, over twelve days of daily work. [MK: your own verdict, once you've read it.]

I'm telling the story of how I built Agent Wars (and am still adding to it) in *[Standing Orders](https://standingorders.substack.com)*.

You can learn more about me on [LinkedIn](https://www.linkedin.com/in/mkitchin/).

## Why I'm Sharing This

<!-- Draft in the owner's voice: review before publishing. -->

For the same reason as before: to offer what I've learned, and to give others a chance to blow up their (not) favorite LLMs, too. The port adds a second reason, which is a worked example of moving a codebase between stacks with agents, with the plans, the decisions and the effort numbers all in the open.

I still don't intend to charge money for Agent Wars, now or ever. One caveat: the terrain data carries a non-commercial term (see [License](#license)), so a paid build would need other data.

### Where We Go From Here

<!-- Draft in the owner's voice: review before publishing. -->

I currently plan to:

1. Publish the preview download, with a match video, and fix what the first players find.
2. Finish the checks that no automated test can make: the Linux and macOS downloads on real machines, and a free store release if the data's terms allow it.
3. [MK: what comes after the port, now that the Electron game is no longer where new features land.]

## Play It

Download a build for Windows (x64), Linux (x64) or macOS (universal) from [Releases](https://github.com/michael-kitchin/agent-wars-godot/releases) once the first one is published. The builds are unsigned side-load builds, so Windows and macOS warn before the first launch. Each release lists SHA-256 checksums in `SHA256SUMS.txt`. The steps for each system are under [Install](#install).

### Getting Started

1. When you first run Agent Wars you'll see the title screen. Choose **New game**.

![Title screen.](https://github.com/michael-kitchin/agent-wars-godot/raw/main/doc/media/title-screen.png)

2. On the **New game** screen, pick a map (the global map or one of 23 regions), the number of sides and the options, then add AI opponents.

![New game screen, global map.](https://github.com/michael-kitchin/agent-wars-godot/raw/main/doc/media/global-preview.png)

*The global map's preview. The homes the sides get, and the month, are drawn at random each time, so your preview will differ.*

![New game screen, a regional map.](https://github.com/michael-kitchin/agent-wars-godot/raw/main/doc/media/regional-preview.png)

3. For each AI opponent, click on **Select Model** to enter your [OpenRouter](https://openrouter.ai) API key, reasoning, doctrine, and a model. A side with no model or key is played by a scripted commander that makes no model calls, so you can play without a key.

![No model button.](https://github.com/michael-kitchin/agent-wars-godot/raw/main/doc/media/no-model-button.png)

![Model popover.](https://github.com/michael-kitchin/agent-wars-godot/raw/main/doc/media/model-popover.png)

4. Click **Start game** and play. See [doc/how-to-play.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/how-to-play.md) for the rest.

![Start game button.](https://github.com/michael-kitchin/agent-wars-godot/raw/main/doc/media/start-game-button.png)

5. When the game is over, the **New game** screen shows a summary of the result.

![End-game summary on the New game screen.](https://github.com/michael-kitchin/agent-wars-godot/raw/main/doc/media/first-end-game.png)

### Notes

- At any time you can change models, stop and restart AI reasoning, or check on spend by opening the **Command** tab.

![Command tab.](https://github.com/michael-kitchin/agent-wars-godot/raw/main/doc/media/command-tab.png)

- When the AIs are done planning, the **Ready** button turns green. Click it to execute planned orders and start the next turn. You can play all you want with the AI disabled, which is a good way to get used to the controls without spending tokens.

![Ready button.](https://github.com/michael-kitchin/agent-wars-godot/raw/main/doc/media/ready-done-open.png)

- The game menu holds Save game…, Load game… and Playback…. The game saves every turn, and Continue on the title screen opens the newest unfinished match.

![Game menu.](https://github.com/michael-kitchin/agent-wars-godot/raw/main/doc/media/save-load-menu.png)

- Play with friends: one person hosts and opens a lobby, and the others join by address. See [Play With Friends](#play-with-friends).

![The lobby of a hosted match.](https://github.com/michael-kitchin/agent-wars-godot/raw/main/doc/media/network-lobby.png)

- A model key that you type is saved encrypted for your Windows account, kept in memory only on Linux and macOS, and never written to the log or to a match file.

### See the Prompts (and Everything Else)

Formatted examples of one consultation are in the repo: [doc/ai-commander-prompts/example-strategic-prompt.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/ai-commander-prompts/example-strategic-prompt.md) and [doc/ai-commander-prompts/example-strategic-response.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/ai-commander-prompts/example-strategic-response.md). The prompt documents are in [doc/ai-commander-prompts/](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/ai-commander-prompts/README.md). A match file that was started with full detail on (`--full-detail on`, or the new-game option) also holds every prompt, reply and random draw. Warning: such a file grows much larger and holds everything every commander was told, so turn it on only for a match you mean to keep. See [doc/save-files.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/save-files.md). [doc/hybrid-ai.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/hybrid-ai.md) and [doc/ai-tools.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/ai-tools.md) explain what goes into a consultation and how the engine answers.

## What's Inside

![A fleet selected on the global map, with a march queued across the Indian Ocean.](https://github.com/michael-kitchin/agent-wars-godot/raw/main/doc/media/global-fleet-crossing.png)

- **A hybrid AI opponent.** The engine pre-computes a briefing (an ASCII hex map, Markdown tables of units and threats, and attention flags) before it consults the model. Standing orders carry the plan forward on turns the model isn't consulted, and events decide when it is. Any OpenRouter model can play; one without tool calls plays without the [planning tools](#the-opponents-tools). See [doc/hybrid-ai.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/hybrid-ai.md).
- **A real-Earth hex grid at two scales.** Strategic play uses H3 resolution 1 on the global map, or 2 or 3 on a regional map. Tactical battles sit three resolutions finer. Terrain, roads, place names and climate come from public datasets through offline Python pipelines in `tools/`, and ship as zipped packs with checksums.
- **A 3D map.** The map is drawn as raised terrain from the seat's view, with coastlines, borders, roads, railways, place names, unit pieces, build panels, a minimap and a camera that glides.
- **Simultaneous turns.** Everyone plans, then the engine resolves air strikes, air drops, ranged fire, movement, ferry and melee in a fixed phase order, with optional zoomed-in tactical battles. The rules are in [doc/combat-rules-v4.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/combat-rules-v4.md).
- **Every seat is a peer.** One host owns the match and every client sees only what its seat may see. The host is the same program whether it runs in the client, in a console or on a dedicated machine ([doc/multiplayer-v1.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/multiplayer-v1.md)).
- **Save, load and replay.** Every match is written to a file as it plays. You can load one, replay a finished one, step back through turns, and open recordings of the Electron game.
- **Guardrails.** `dotnet test` runs unit tests, tests ported from the reference, parity tests against its golden data, and checks over the repository itself (naming, project references, notices, line endings). Pull requests run them on Windows and Linux.

### Hex Scales

Every map is a grid of [H3](https://h3geo.org) cells, Uber's hierarchical hexagon index. A battle zooms in three resolutions, so one strategic hex contains 343 tactical cells (286 under one of H3's twelve pentagons), plus three rings of neighboring cells.

| H3 resolution | Used for | Average hex | Edge | About the size of |
|---|---|---|---|---|
| 1 | Global strategic map (842 hexes) | 609,800 km² | 483 km | Ukraine |
| 2 | Strategic map for 6 regions | 86,800 km² | 183 km | Austria |
| 3 | Strategic map for 17 regions | 12,400 km² | 69 km | Montenegro |
| 4 | Global battles | 1,770 km² | 26 km | Greater London |
| 5 | Battles on resolution 2 maps | 253 km² | 9.9 km | Malta |
| 6 | Battles on resolution 3 maps | 36 km² | 3.7 km | Macau |

Each of the 23 regional maps holds 242 to 608 strategic hexes: "Middle Africa North" is the smallest and "Central America" the largest. [doc/region-vs-region.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/region-vs-region.md) lists every map, its homes and its costs. Cell areas and edge lengths are averages from the H3 library.

### Where the Data Comes From

The offline pipelines sample rasters and vector layers, index the cells with H3, and ship the results as zipped packs in `data/generated/` (see [doc/terrain-pipeline.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/terrain-pipeline.md)).

| Layer | What it drives | Source |
|---|---|---|
| Land cover | Forest, desert, arctic and plains | [EarthEnv](https://www.earthenv.org/landcover) 1 km consensus land cover |
| Topography | Mountain cells and the 3D relief | [EarthEnv](https://www.earthenv.org/topography) ruggedness, slope and elevation, and GMTED2010 |
| Climate | Each hex's weather in each month | [CHELSA V2.1](https://www.chelsa-climate.org/datasets/chelsa_climatologies) 1981-2010 monthly mean temperature and precipitation |
| Water, coasts, borders, names | Water and coast cells, hairline coasts, national and state borders, place names | [Natural Earth](https://www.naturalearthdata.com) 1:10m |
| Cities, ports, airfields | Urban cells, so the economy, and where naval and air units are built | Natural Earth urban areas, airports and ports |
| Roads and railroads | Cheaper movement through a battle cell | Natural Earth roads and railroads |
| Flags | Unit origin flags | Country flags and iso3166-flags, packed into one picture |

Weather per month: "snow" at 0 °C or below, "rain" at 120 mm or more, "heat" at 23 °C or more, and mild when none of those match, checked in that order. Credits and license terms are in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) and [doc/licensing-and-data-v1.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/licensing-and-data-v1.md).

### How the Economy Works

Production is based on real-world urban land cover. Each strategic hex earns one point per turn for every intact urban cell inside it, and a queued unit spawns once its hex has saved enough points. Each air-strike hit destroys urban cells for good, so bombing a city cuts its output for the rest of the match.

| Unit | Cost | The hex also needs |
|---|---|---|
| Infantry | 20 | 1 urban cell |
| Armor | 40 | 2 urban cells |
| Air | 60 | 5 urban cells and an airport |
| Naval | 100 | 10 urban cells and a seaport |
| Fortification | 20 | One intact city cell. Not a unit, and not capped |
| Credits | The map's infantry price | Adds 20 credits on every map. Not a unit, and not capped |

These are the global map's numbers. Each regional map rescales costs, minimums and strike size from its own urban counts, keeping the price ratio between the unit types ([doc/region-vs-region.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/region-vs-region.md), Costs and Limits). Mercenary upkeep uses the global figures on every map: infantry 5 (Advanced 10), armor 10 (20), naval 25 (50), air 15 (30). A queue spends in the side's home, or on a hex that holds one of its units or fortifications. Elsewhere it pauses and loses its points at the end of the turn.

### The Opponent's Tools

The opponent plans and manages its forces through groups of tools: engine services with JSON schemas that return the same result for the same game state, offered to the model through OpenRouter function calling.

| Group | What the model gets | Tools |
|---|---|---|
| Planning | Multi-turn routes, distances, the map and the rules | `plan_route`, `check_distance`, `get_map`, `rules` |
| Assessment | Threats, terrain and occupants | `assess_unit`, `assess_hex` |
| Estimation | Analytic hit odds for a proposed attack | `estimate_combat` |
| Memory | Notes it saved on earlier turns | `memory_read` |
| Orders | The standing orders it has assigned | `query_orders` |
| Production | Income, build options, queues and hiring | `query_production`, `set_build_queue`, `query_mercenaries`, `hire_mercenaries` |

Memory writes and standing-order changes travel in the model's JSON reply. The full catalog is in [doc/ai-tools.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/ai-tools.md).

## How It Was Built

<!-- Draft in the owner's voice: review before publishing. -->

Every line of production code was written by coding agents, in [Claude Code](https://claude.com/claude-code). I wrote the prompts that drove the agents and the rules they follow (the rules are in `.cursor/rules/` and imported by `CLAUDE.md`); the agents also wrote the plans and most of the documentation. All of it is in the repository: the plans and decisions of each milestone are in `.spec/`, and the product documentation is in [doc/](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/README.md).

The port ran from December 11 to December 28, 2026 (local time, UTC−7), as 66 pull requests, plus the golden-data exports in the reference clone, which had none. Most pull requests were one milestone each, and a few were fixes between milestones. I numbered them with a G prefix by stage: G0 and G1 for groundwork, G2 and G3 for the core, G4 and G5 for the client and battles, G6 for network play, G7 for the visual passes and G8 for packaging and fixes. The pull requests after the release candidate have names in place of numbers, such as UX gaps, Splash and Weather effects. The core passed its parity gate against the Electron game on December 19 ([doc/parity-gate.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/parity-gate.md)).

I wasn't sure at the start how well agents would do Godot .NET work, so an early milestone (G0.2) was a throwaway toy project to find out, and [doc/agent-effectiveness.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/agent-effectiveness.md) records how each milestone went. Network play (G6.1) and the tactical battle rules (G3.7) took the most time and tokens, which matches how much of the Electron game's behavior each had to carry over or newly design. The parity gate comes third in time, and that was mostly the agents checking their own work against the reference.

### Time and Tokens

The numbers below come from the Claude Code transcripts of this repository (the main working folder and the map worktree), plus the transcripts of the work in the reference clone that the port needed (the golden-data exports). A small tool counts them: `python -m tools.effort_stats`. It reads the transcripts and the pull requests and writes only per-milestone totals, never a prompt, a reply or a path. The CSVs are in [doc/data/](https://github.com/michael-kitchin/agent-wars-godot/tree/main/doc/data) and the pictures are made by `python -m tools.doc_charts`.

The transcripts hold 61,064 model calls and 11.69 billion tokens in total. About 97% were cache reads (a long session re-reads its whole context on every call), 274 million were cache writes, and 52 million were output. Calls are counted once even when a transcript records them twice. Calls made on `main` itself, with no branch, are in an Unattributed row.

Sonnet 5.5 made 7.39 billion of those tokens, Opus 5.5 3.98 billion, Sonnet 5.6 0.32 billion, and Haiku 5.5 almost none.

Agents were at work for 253 hours of the 399 hours of the calendar, from the first commit to the last merge. That is the time when at least one milestone was active, so two sessions that ran at once count once. A gap of more than two hours between neighboring events counts as idle and is left out, so sessions that sat overnight don't count as work.

The tables and charts below count each milestone on its own, as the time from its first commit to its merge, plus a planning allowance from its first transcript message to its first commit. Up to three milestones ran at once in separate sessions and worktrees, such as the parity gate, network play and the reference bug fixes on December 18 to 21, so the milestones' hours add up to 409, more than both the 253 active hours and the calendar. Read the milestone hours as effort that the agents spent on each piece of work, and the 253 hours as the time the work took, and neither as hours of my own.

![Hours and tokens by stage.](https://github.com/michael-kitchin/agent-wars-godot/raw/main/doc/media/hours-and-tokens-by-stage.png)

| Stage | Milestones | Hours | Share | Tokens | Share |
|---|---:|---:|---:|---:|---:|
| Groundwork | 6 | 14 | 3% | 0.14 B | 1% |
| Core port | 11 | 114 | 28% | 3.81 B | 33% |
| Client and map | 15 | 110 | 27% | 3.53 B | 30% |
| Network play | 2 | 58 | 14% | 1.44 B | 12% |
| Release | 8 | 45 | 11% | 0.93 B | 8% |
| Fixes and cleanup | 25 | 69 | 17% | 1.71 B | 15% |

![Hours and tokens by domain.](https://github.com/michael-kitchin/agent-wars-godot/raw/main/doc/media/hours-and-tokens-by-domain.png)

| Domain | Milestones | Hours | Share | Tokens | Share |
|---|---:|---:|---:|---:|---:|
| Foundation | 6 | 15 | 4% | 0.21 B | 2% |
| Core rules | 7 | 75 | 18% | 1.91 B | 16% |
| AI and messages | 3 | 27 | 7% | 1.18 B | 10% |
| Battles | 3 | 45 | 11% | 1.51 B | 13% |
| Interface | 14 | 81 | 20% | 2.77 B | 24% |
| Map and visuals | 8 | 37 | 9% | 0.78 B | 7% |
| Multiplayer | 2 | 58 | 14% | 1.44 B | 12% |
| Packaging | 7 | 25 | 6% | 0.59 B | 5% |
| Fixes | 17 | 46 | 11% | 1.19 B | 10% |

The domain grouping puts the network play and the tactical battles in their own rows. The largest milestones were:

| Milestone | What | Hours | Tokens |
|---|---|---:|---:|
| G6.1 | Network play | 49.2 | 1.33 B |
| G3.7 | Tactical battle rules | 30.1 | 1.01 B |
| G3 gate | Core parity gate | 27.2 | 0.66 B |
| G8.2 | Reference bug fixes | 19.6 | 0.35 B |
| G4.1 | Playable map | 15.8 | 0.62 B |
| G4.2 | Console panels and dialogs | 15.3 | 0.83 B |

![Hours and tokens by milestone.](https://github.com/michael-kitchin/agent-wars-godot/raw/main/doc/media/hours-and-tokens-by-milestone.png)

![Tokens by kind and by model.](https://github.com/michael-kitchin/agent-wars-godot/raw/main/doc/media/tokens-by-kind-and-model.png)

![The milestones on the calendar.](https://github.com/michael-kitchin/agent-wars-godot/raw/main/doc/media/milestone-timeline.png)

The summed and active hours are `summed_hours` and `active_hours` in [doc/data/effort-summary.csv](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/data/effort-summary.csv). The per-milestone figures are in [doc/data/effort-by-milestone.csv](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/data/effort-by-milestone.csv), the model split in [doc/data/effort-by-model.csv](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/data/effort-by-model.csv), the activity in [doc/data/effort-activity.csv](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/data/effort-activity.csv) and the method in [tools/effort_stats/README.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/tools/effort_stats/README.md). The CSVs are in UTC, and this README's dates are in local time.

## Architecture

```mermaid
flowchart LR
    subgraph Host["One host owns the match"]
        Core["AgentWars.Core<br/>rules, state, AI, maps, saves"]
        HostSession["AgentWars.Host<br/>session, seats, protocol"]
        Core --- HostSession
    end
    Models["OpenRouter<br/>(only when a model leads a seat)"]
    Packs[("data/generated<br/>map packs")]
    Packs --> Core
    Core -. consults .-> Models
    HostSession <-->|"TLS, one view per seat"| Client1["Godot client<br/>seat 1 (a person)"]
    HostSession <-->|"TLS, one view per seat"| Client2["Godot client<br/>seat 2 (a person)"]
    HostSession --- AI["AI seats<br/>(model or scripted)"]
    Client1 --- Pres["AgentWars.Presentation<br/>labels, charts, replay stepping"]
```

`AgentWars.Core`, `AgentWars.Host` and `AgentWars.Presentation` never reference Godot. The Godot project is presentation and input and holds no rules. One host owns the game state, rolls the dice, calls the models and writes the match file, and a client receives only what its seat may see. [doc/architecture-v1.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/architecture-v1.md) has the design rules, the project layout, the protocol and the map rendering.

## Install

The downloads are on the [releases page](https://github.com/michael-kitchin/agent-wars-godot/releases). Each release has one archive for each platform, and `SHA256SUMS.txt`, which lists all of them. The game isn't signed yet, so Windows and macOS warn about an unknown publisher.

### Install on Windows

1. Unzip the download anywhere and start `AgentWars.exe`.
2. Windows shows "Unknown publisher", and SmartScreen may say it protected your PC. Choose More info, then Run anyway.
3. To check the download, run `Get-FileHash -Algorithm SHA256 <the zip>` in PowerShell and compare the result with the line for the zip in `SHA256SUMS.txt`.

### Install on Linux

The Linux download is a `.tar.gz` for 64-bit x86 machines. It was built and started in a clean Ubuntu 24.04 container with no display. A person hasn't yet tested it on a desktop, so please [report](https://github.com/michael-kitchin/agent-wars-godot/issues) what you find.

1. Install what the game needs. On Ubuntu 24.04 that's two libraries and a graphics driver with Vulkan support. Other distributions have packages of the same kind.

   ```sh
   sudo apt install libicu74 libfontconfig1 mesa-vulkan-drivers
   ```

2. Check the download: `sha256sum --check --ignore-missing SHA256SUMS.txt`, in the folder that holds both files.
3. Unpack it with `tar -xzf <the archive>` and start `./AgentWars.x86_64` in the new folder. The program and the host program are already executable.

A model key that you type is kept in memory only on Linux, so type it again each time you start the game.

### Install on macOS

The macOS download is a universal build, an app in a zip. It's been exported but never started, because no Mac was available to test it, and it isn't notarized. It waits for a test on a real Mac and for signing, so there may be a problem that nothing has shown yet. If you want to try it, unzip it, remove the quarantine mark from the folder with `xattr -dr com.apple.quarantine <the unpacked folder>`, and open `Agent Wars.app`. [doc/dedicated-host.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/dedicated-host.md) has the steps for its host program.

### Models and Keys

Each AI commander is led by a language model that you pay for through [OpenRouter](https://openrouter.ai). Make an account there, create a key, and type it into the commander's settings on the new-game screen, with the model you want. A side with no model or no key is played by a built-in commander that makes no model calls, so you can play without a key. A key that you type is saved encrypted for your Windows account on Windows, and kept in memory only on Linux and macOS. The game never writes a key to its log or to a match file.

## How to Play

[doc/how-to-play.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/how-to-play.md) is the player's guide, from the new-game screen to the end of a match. The game's menu entry How to play and the Help button on the top bar open it in your browser.

## Preview

The first download is the preview, `0.1.0-preview.1`. It's playable but not polished. The rules passed their parity check against the Electron game on December 19, 2026 ([the evidence](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/parity-gate.md)), and the port, as built from this code, has fixed that game's own bugs. The preview download may still have them, and a download built from this code doesn't. You can start a match on any of the 24 maps, play with friends over a network, fight tactical battles, watch an all-AI match, save and load a match, replay it, and open a recording of the Electron game. On the wide global view the Production layer is a little slower than the rest of the map. The plan is in [doc/devleopment-plan-godot-v2.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/devleopment-plan-godot-v2.md).

## Play With Friends

Two to six sides can play one match over a network, each led by a person or by an AI commander. One player hosts, and the match runs on that player's computer. Everyone needs the same version of the game. Only the host needs a model key, and only when a model leads a side.

**To host:**

1. On the title screen, choose Host multiplayer. Pick the map and the options, and set each seat to Human, AI or Closed.
2. Press Open to players. Choose a password, keep the port at 47800 unless you need another, and confirm. Nobody can join before you do this. The window then lists your computer's addresses on your own network.
3. Give your friends the address, the port and the password.
4. Press Start game when every Human seat has a player and each player has picked a home.

**To join:** choose Join multiplayer, type your name, the host's address and the password, take a seat, and pick a home.

**The firewall.** The first time you open the game to players, Windows may ask whether it may use the network. Allow it on private networks for a game at home. On Linux, open the TCP port in your firewall tool. Friends on the same network need nothing else.

**Over the internet.** Your router must pass the port on to your computer. Look for "port forwarding" in the router's settings, and forward TCP port 47800, or the one you chose. Then give your friends your public address, which the router's status page usually shows. The game doesn't set this up for you, and it has no relay and no matchmaking.

**The password.** Choose a long one that you use nowhere else, and tell it only to the people you invite. Without one, anyone who can reach your computer can join, and your friends can't tell whether they reached your computer or somebody else's. The connection is encrypted either way.

**When someone drops or leaves,** the seat is kept for them, and they can come back with Rejoin on the join screen. Meanwhile the side follows its standing orders. The host can choose other rules in the lobby, such as pausing to ask or a turn timer.

**When the host leaves,** the match ends for everyone. The game saves every turn, so the host can open it again later: choose Host multiplayer, then Load saved match, and let everyone join again. During a match, the host can also choose Load game… in the game menu, which ends the match for everyone and opens the saved match's lobby. After a finished match, New match takes the same people back to the lobby.

**A host with no player.** If you're used to a command line, you can also host with no window and no player, on a machine that stays on. Every download holds the program and a guide to it: `DEDICATED-HOST.md` beside the game, with a sample settings file, `dedicated-host.json`. The same guide is [doc/dedicated-host.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/dedicated-host.md) on GitHub.

## Reporting and Building

**Reporting a problem.** Open Settings, choose About and press Open log folder. On Windows the folder is `%APPDATA%\Godot\app_userdata\Agent Wars\logs`, and on Linux `~/.local/share/godot/app_userdata/Agent Wars/logs`. Attach `godot.log` to a GitHub issue or an email. When the problem was in an earlier run, also attach the newest older `godot*.log`, because each start begins a new `godot.log`. A person who runs the host program (`local`, `host` or `dedicated`) attaches the newest `host-*.log` from `%LOCALAPPDATA%\AgentWars\logs` on Windows or `~/.local/share/AgentWars/logs` on Linux, or the file that `--logs` names; the program prints its path at the start. The log never holds a key or a message, and the game's own lines show your home folder as `~`. The game sends nothing anywhere.

**Saved matches.** The game writes every match to a file as it plays, in `%LOCALAPPDATA%\AgentWars\matches` on Windows and `~/.local/share/AgentWars/matches` on Linux. Open one with Continue or Load game on the title screen, with Load game… in the game menu, with Host multiplayer and Load saved match, or from a command line with `AgentWars.exe -- "load=<match file>"`. A match file holds what every side did and said, so share one only with people who may read all of it.

**Building from source.** [AGENTS.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/AGENTS.md) lists the commands, from `dotnet build` to the checks, and the setup of Godot 4.7.2 (mono). The owner's steps for publishing are in [doc/release-checklist.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/release-checklist.md).

**The Electron game.** Its [README](https://github.com/michael-kitchin/agent-wars/blob/v3.10.3/README.md) and play documents at tag `v3.10.3` describe the rules and the interface that this port follows.

**Data.** The terrain is derived from EarthEnv land cover, which allows non-commercial use only. See [License](https://github.com/michael-kitchin/agent-wars-godot/blob/main/README.md#license).

## Status

**Status:** early build. The solution and a console program exist. The map packs and their loader, the pipelines, the hex geometry, the terrain cover rules, the match state with its opening units, the home loss, knockout and win rules, movement, standing orders, fog of war, control, production, fortifications, credits and mercenaries are ported, and the host plays them for human and AI seats on any map. Combat, air power and weather are ported too, and units fight. Cargo orders and Neutral's transports are ported too.

The AI's prompts, tools, replies and consultation loop are ported, and a model can lead an AI seat when the console names one and the environment holds a key, or when the player gives the side a key and a model on the new-game screen. No automated test calls a real model. Messages, stances and agreements are ported too: players and AI commanders write to each other, model-led commanders talk before their orders, and they make agreements within limits that the host seat can change. The Godot client shows what the commanders say, and players write to other sides from its chat panel.

Tactical battles are ported too, with the talks and truces inside them: the host plays them for human and AI seats, and a model can lead an AI party. An observer of a match between AI sides watches the battles that the host offers on the same tilted map, with a battle header, the force bar, each beat's dice and a result, when the new-game screen or the console turns AI-only battles on. A player fights a battle from the list that Ready offers or from a marker on a contested hex, with every kind of order, its cargo edits, the hex tips, a report of each beat and a summary at the end, and the game then presses Ready for the player. A match with a human seat offers those battles by default, and the game menu's Offer tactical battles switches the list off; a new game on the new-game screen starts with AI-only battles on Default, and a match started with `match=` and `observe=on` turns them on only with `ai-only-battles=`.

The host writes every match it hosts to a file, with a history of each step, and loads one: the console's `--load` and the client's `load=` open a saved match and play it on, with a seat turned over to the AI or given back, and the client keeps the newest five automatic saves. The multiplayer lobby also opens a saved match. The game menu's Save game… copies the running match to a file, and Load game…, on the game menu and the new-game screen, opens a saved match in solo play from a list of the newest ones or with Browse…, and a file that Save game… wrote always as a copy. The host player of a match between computers loads one from the game menu too, which ends that match for everyone and opens the saved match in a new lobby. The title screen offers Continue, the newest unfinished saved match, and Load game. P and the game menu's Playback… step back through the turns of the running match, as the seat saw them, and inside a battle through its beats, and replay a finished match from its file on the computer that hosted it.

The Godot client opens on a splash screen while it loads the global map, then on a title screen, leads from it to a new-game screen, and plays a match in its own process. It draws the map as raised terrain from the seat's view, with territory borders, unit pieces, marks and a minimap, and the coastline, national and state borders, roads, railways and place and city names. A human can give every kind of order, and loads and lands units from the stack callout, sets build queues on the map and hires mercenaries there. Each resolved turn is summed up in a toast and in the Reports tab. The console's Orders, Reports and Command tabs are built, with the commanders' cards and activity log on Command, and its Build and Forces tabs list every build queue and unit of the seat, and its Players tab, built for a match between computers, is shown disabled in solo play.

People play one match together over a network: one hosts and opens the lobby, the others join by address, and every seat is a peer whether a person or an AI commander plays it. The host's New match brings the same people back to a lobby after a match.

The minimap has its tabs, a legend and the weather, tech and production layers. Hovering a hex shows its facts, and the Settings dialog holds the match's options and the player's own settings for this computer. What the AI commanders say shows in a window and is kept in Reports, and the host records every side's statistics each turn. The charts dialog, on the C key, shows them as line charts with the AI commanders' stances, agreements and postures turn by turn. Each resolved turn plays back with its dice, and an all-AI match can be observed. A finished match shows its result on the new-game screen, with every side's place, status, commander and cost. Scripted commanders play the AI seats that have no model or key, and a side that has both is led by its model. The interface follows the reference's, and each element document in `doc/ux/` lists what still differs and why. The map has terrain hints that stand taller toward the middle of a region, with evergreen trees outside the tropics and deciduous trees between them, and urban blocks with heaps of rubble on lost cities, which a battle's map shows too, ground materials, shallow water with a glint and waves, softer shadows with ambient occlusion and a faint haze, rain, snow and heat on the map, with a cloud deck, falling rain and snow and a heat shimmer at the closest views, and a camera that glides. Units stand as hovering game pieces and production figures on build panels, marks and lost pieces move, and flights, strikes and missiles arc.

The client also opens recordings of the Electron game and replays them turn by turn on the same map, with the sight lines, the charts and the result of a finished match. It can't continue an Electron match.

The client also keeps a proof of the 3D map, which draws any of the 24 maps with sample units and can open a battle on one hex.

The Electron build (3.10.3) remains the live game.

## License

Source code written for this port is under the [MIT license](LICENSE). Data terms, including the non-commercial term on the EarthEnv land cover the terrain is derived from, are described in [doc/licensing-and-data-v1.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/licensing-and-data-v1.md). The packages that ship, and the datasets behind the map packs, are listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
