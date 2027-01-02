# Agent Wars (Godot Port)

[![Checks](https://github.com/michael-kitchin/agent-wars-godot/actions/workflows/checks.yml/badge.svg?branch=main)](https://github.com/michael-kitchin/agent-wars-godot/actions/workflows/checks.yml?query=branch%3Amain)
[![Release](https://img.shields.io/github/v/release/michael-kitchin/agent-wars-godot?include_prereleases)](https://github.com/michael-kitchin/agent-wars-godot/releases)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

> **Pre-release.** This is an early preview of the port, and a lot of it hasn't been tested thoroughly yet (multiplayer in particular). Expect rough edges, and please [report what you find](https://github.com/michael-kitchin/agent-wars-godot/issues).

A turn-based grand strategy game on a real-Earth hex map, where your opponent is a large language model you choose. This is the Godot 4.8 .NET (C#) port of [Agent Wars](https://github.com/michael-kitchin/agent-wars), the Electron game. The port keeps the rules and the AI, moves the client to Godot with a 3D map, and builds multiplayer in from the ground up. Coding agents wrote the code and most of the documentation. I set the direction, wrote the prompts and coding rules, and reviewed the results.

Agent Wars is a WEGO game ("we go"), where nobody can see what the others are planning. For each turn, every side creates combat, movement, and production orders at the same time, based on a partial, subjective view of the battlefield. Once everyone is ready, the game executes the orders and determines the outcomes (think: "Axis & Allies" meets "Diplomacy", with a software referee). Any seat can be a person or an AI commander, so a match can be one person against models, friends against each other over a network, or models against models while you watch.

**[Play It](#play-it) · [Why This Exists](#why-this-exists) · [Why I'm Sharing This](#why-im-sharing-this) · [What's Inside](#whats-inside) · [How It Was Built](#how-it-was-built) · [Architecture](#architecture) · [Install](#install) · [Reporting and Building](#reporting-and-building) · [Status](#status) · [License](#license)**

https://github.com/user-attachments/assets/c3f2dfdf-f302-41b9-98bf-84ddbba282b7

*Claude Sonnet 5.5, DeepSeek V4.1 Flash, GPT-6.1 Sol and Gemini 3.5 Flash-Lite in a four-way match over Western Europe: about an hour of play in three minutes, with only model think time removed.*

## Why This Exists

The Electron game was my crash course in agentic development, and I said at the time that I planned to regenerate it in C#/[Godot](https://godotengine.org/) once I'd learned what I came for. This is that regeneration. I wanted to find out whether agents could carry a finished, rule-heavy game across to a different language and engine, and what it'd cost in hours and tokens (the numbers are further down).

I chose this approach because:

- The Electron game gave me something rare for a port: a complete reference to check against. I exported golden data from it (loaded maps, strategic and combat rules, recorded matches) and held the C# engine to it until the parity check passed on December 19, 2026. Since then the C# engine is the authority on the rules, and the documents follow it.
- I wanted multiplayer to be part of the design from the first line. In the Electron game it would have meant rewriting it, so every seat here is a peer of one host, human or AI. Multiplayer mattered both because I've never implemented this kind of netcode myself before, and because adding new features is a common justification for a port.
- I wanted to see what happens to a codebase's documentation when agents write it and tests check it, over a couple weeks of daily work. The verdict is: They did ok. Nearly perfect where there was effective coverage from my docs and golden record, and so-so everywhere else (in other words: where agents derived intent from just the code).

I'm telling the story of how I built Agent Wars (and am still adding to it) in *[Standing Orders](https://standingorders.substack.com)*.

You can learn more about me on [LinkedIn](https://www.linkedin.com/in/mkitchin/).

## Why I'm Sharing This

For the same reason as before: to offer what I've learned, and to give others a chance to blow up their (not) favorite LLMs, too. The port adds a second reason, which is a worked example of moving a codebase between stacks with agents, with the plans, the decisions and the effort numbers all in the open.

I still don't intend to charge money for Agent Wars, now or ever.

### Where We Go From Here

I currently plan to:

1. Publish the preview download, with a match video, and fix what the first players find.
2. Test the Linux and macOS downloads on real machines, and look into a free store release.
3. More features, including local LLM support via Ollama, non-LLM AI (example: [Kev](https://jaredpalmer.com/blog/introducing-kev)), and a web-focused port ([WebAssembly](https://webassembly.org/), [Three.js](https://threejs.org/), or similar).

## Play It

The Windows (x64) and Linux (x64) builds of the newest preview are on [Releases](https://github.com/michael-kitchin/agent-wars-godot/releases). The Linux build has been tested only in a container, so please [report what you find](https://github.com/michael-kitchin/agent-wars-godot/issues). The macOS (universal) build follows once it has been tested on a Mac. [Install](#install) has the steps for each system.

### Getting Started

1. When you first run Agent Wars you'll see the title screen. Choose **New game**.

![Title screen.](https://github.com/michael-kitchin/agent-wars-godot/raw/main/doc/media/title-screen.png)

2. On the **New game** screen, pick a map (the global map or one of 23 regions), the number of sides and the options, then add AI opponents.

![New game screen, global map.](https://github.com/michael-kitchin/agent-wars-godot/raw/main/doc/media/global-preview.png)

*The global map's preview. Every new game opens with random homes and a random starting month.*

![New game screen, a regional map.](https://github.com/michael-kitchin/agent-wars-godot/raw/main/doc/media/regional-preview.png)

3. For each AI opponent, click on **Select Model** to enter your [OpenRouter](https://openrouter.ai) API key, reasoning, doctrine, and a model. No key? Leave a side without a model, and the built-in commander plays it for free.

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

### See the Prompts (and Everything Else)

Formatted examples of one consultation are in the repo: [doc/ai-commander-prompts/example-strategic-prompt.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/ai-commander-prompts/example-strategic-prompt.md) and [doc/ai-commander-prompts/example-strategic-response.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/ai-commander-prompts/example-strategic-response.md). The prompt documents are in [doc/ai-commander-prompts/](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/ai-commander-prompts/README.md). A match file that was started with full detail on (`--full-detail on`, or the new-game option) also holds every prompt, reply and random draw. Warning: such a file grows much larger and holds everything every commander was told, so turn it on only for a match you mean to keep. See [doc/save-files.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/save-files.md). [doc/hybrid-ai.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/hybrid-ai.md) and [doc/ai-tools.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/ai-tools.md) explain what goes into a consultation and how the engine answers.

## What's Inside

![A fleet selected on the global map, with a march queued across the Indian Ocean.](https://github.com/michael-kitchin/agent-wars-godot/raw/main/doc/media/global-fleet-crossing.png)

- **A hybrid AI opponent.** The engine pre-computes a briefing (an ASCII hex map, Markdown tables of units and threats, and attention flags) before it consults the model. Standing orders carry the plan forward on turns the model isn't consulted, and events decide when it is. Any OpenRouter model can play; one without tool calls plays without the [planning tools](#the-opponents-tools). See [doc/hybrid-ai.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/hybrid-ai.md).
- **A real-Earth hex grid at two scales.** Strategic play uses H3 resolution 1 on the global map, or 2 or 3 on a regional map. Tactical battles sit three resolutions finer. Terrain, roads, place names and climate come from public datasets through offline Python pipelines in `tools/`, and ship as zipped packs with checksums.
- **A 3D map.** The map is drawn as raised terrain from the seat's view, with coastlines, borders, roads, railways, place names, unit pieces, build panels, a minimap and a camera that glides. Cities stand on a street grid, with lights on their tall blocks. Territory glows in its side's color, hexes out of sight are darker, and a neon line marks where opposing units meet. You can turn off each effect in Settings.
- **Simultaneous turns.** Everyone plans, then the engine resolves air strikes, air drops, ranged fire, movement, ferry and melee in a fixed phase order, with optional zoomed-in tactical battles. The rules are in [doc/combat-rules-v4.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/combat-rules-v4.md).
- **Units that wear down and earn ranks.** Most units take two or three hits to destroy, in battles too, and a city can repair them. Rain, snow and heat wear down infantry and armor caught outside a large city that their side controls. Each unit keeps a service record, and a unit that survives enough fights earns a rank, which can protect it from the weather and halve its repair price. The guide covers [damage](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/how-to-play.md#damage-and-repair) and [ranks](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/how-to-play.md#service-and-ranks).
- **Every seat is a peer.** One host owns the match and every client sees only what its seat may see. The host is the same program whether it runs in the client, in a console or on a dedicated machine ([doc/multiplayer-v1.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/multiplayer-v1.md)).
- **Save, load and replay.** Every match is written to a file as it plays. You can load one, replay a finished one, step back through the turns and battles of a match, and open recordings of the Electron game, battles included.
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
| Infantry | 30 | 1 urban cell |
| Armor | 80 | 2 urban cells |
| Air | 90 | 5 urban cells and an airport |
| Naval | 150 | 10 urban cells and a seaport |
| Fortification | 20 | One intact city cell. Not a unit, and not capped |
| Credits | 20 | Adds 20 credits on every map. Not a unit, and not capped |

These are the global map's numbers with the Step losses option on, as a new match has it. With it off, infantry costs 20, armor 40, air 60 and naval 100. Each regional map rescales costs, minimums and strike size from its own urban counts, keeping the price ratio between the unit types ([doc/region-vs-region.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/region-vs-region.md), Costs and Limits). Mercenary upkeep uses the global figures on every map: infantry 8 (Advanced 15), armor 20 (40), naval 38 (75), air 23 (45). A queue spends in the side's home, or on a hex that holds one of its units or fortifications. Elsewhere it pauses and loses its points at the end of the turn. Repairing a damaged unit in a city comes out of that hex's points before its queue.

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

Every line of production code was written by coding agents, in [Claude Code](https://claude.com/claude-code). I wrote the prompts that drove the agents and the rules they follow (the rules are in `.cursor/rules/` and imported by `CLAUDE.md`); the agents also wrote the plans and most of the documentation. All of it is in the repository: the plans and decisions of each milestone are in `.spec/`, and the product documentation is in [doc/](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/README.md).

The port ran from December 11 to December 31, 2026 (local time, UTC−7), as 76 pull requests, plus the golden-data exports in the reference clone, which had none. Most pull requests were one milestone each, and a few were fixes between milestones. I numbered them with a G prefix by stage: G0 and G1 for groundwork, G2 and G3 for the core, G4 and G5 for the client and battles, G6 for network play, G7 for the visual passes and G8 for packaging and fixes. The pull requests after the release candidate have names in place of numbers, such as UX gaps, Weather effects and Godot 4.8. The core passed its parity gate against the Electron game on December 19 ([doc/parity-gate.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/parity-gate.md)).

I wasn't sure at the start how well agents would do Godot .NET work, so an early milestone (G0.2) was a throwaway toy project to find out, and [doc/agent-effectiveness.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/agent-effectiveness.md) records how each milestone went. Network play (G6.1) and the tactical battle rules (G3.7) took the most time and tokens, which matches how much of the Electron game's behavior each had to carry over or newly design. The parity gate comes third in time, and that was mostly the agents checking their own work against the reference.

### Time and Tokens

The numbers below come from the Claude Code transcripts of this repository, and of the golden-data exports that the port needed from the reference clone. `python -m tools.effort_stats` counts them, and `python -m tools.doc_charts` draws the charts. The CSVs are in [doc/data/](https://github.com/michael-kitchin/agent-wars-godot/tree/main/doc/data), and the counting rules are in [tools/effort_stats/README.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/tools/effort_stats/README.md).

The port took 66,351 model calls and 12.77 billion tokens. About 97% were cache reads (a long session re-reads its whole context on every call), 302 million were cache writes, and 56 million were output. Sonnet 5.5 made 7.39 billion of those tokens, Opus 5.5 4.47 billion, Sonnet 5.6 0.82 billion, Opus 5.6 0.09 billion, and Haiku 5.5 almost none.

Agents were at work for 303 of the 484 calendar hours from the first commit to the moment where the count stops, 9:55 PM on December 31, 2026 (local time). Sessions that ran at once count once, and gaps of more than two hours are left out.

The tables and charts below count each milestone on its own. Up to three ran at once, so their hours add up to 460. These are hours the agents ran, not hours I spent at the keyboard.

![Hours and tokens by stage.](https://github.com/michael-kitchin/agent-wars-godot/raw/main/doc/media/hours-and-tokens-by-stage.png)

| Stage | Milestones | Hours | Share | Tokens | Share |
|---|---:|---:|---:|---:|---:|
| Groundwork | 6 | 14 | 3% | 0.14 B | 1% |
| Core port | 11 | 114 | 25% | 3.81 B | 30% |
| Client and map | 15 | 110 | 24% | 3.53 B | 28% |
| Network play | 2 | 58 | 13% | 1.44 B | 11% |
| Release | 11 | 50 | 11% | 1.01 B | 8% |
| Fixes and cleanup | 31 | 105 | 23% | 2.42 B | 19% |
| Godot 4.8 upgrade | 1 | 10 | 2% | 0.25 B | 2% |

The Godot 4.8 upgrade row covers everything built on that branch: the upgrade itself, the popup fixes, the damage to battle sub-units and five new map effects. Its count stops just before its pull request was opened. Another 0.16 billion tokens (1%) were used outside any milestone's branch. They count in the totals and shares but have no row.

![Hours and tokens by domain.](https://github.com/michael-kitchin/agent-wars-godot/raw/main/doc/media/hours-and-tokens-by-domain.png)

| Domain | Milestones | Hours | Share | Tokens | Share |
|---|---:|---:|---:|---:|---:|
| Foundation | 7 | 25 | 6% | 0.46 B | 4% |
| Core rules | 10 | 105 | 23% | 2.60 B | 20% |
| AI and messages | 4 | 30 | 7% | 1.19 B | 9% |
| Battles | 3 | 45 | 10% | 1.51 B | 12% |
| Interface | 16 | 84 | 18% | 2.78 B | 22% |
| Map and visuals | 8 | 37 | 8% | 0.78 B | 6% |
| Multiplayer | 2 | 58 | 13% | 1.44 B | 11% |
| Packaging | 10 | 30 | 7% | 0.66 B | 5% |
| Fixes | 17 | 46 | 10% | 1.19 B | 9% |

The domain grouping puts the network play and the tactical battles in their own rows, and the Godot 4.8 upgrade counts under Foundation. The largest milestones were:

| Milestone | What | Hours | Tokens |
|---|---|---:|---:|
| G6.1 | Network play | 49.2 | 1.33 B |
| G3.7 | Tactical battle rules | 30.1 | 1.01 B |
| G3 gate | Core parity gate | 27.2 | 0.66 B |
| Unit upgrades | Unit upgrades | 19.7 | 0.37 B |
| G8.2 | Reference bug fixes | 19.6 | 0.35 B |
| G4.1 | Playable map | 15.8 | 0.62 B |
| G4.2 | Console panels and dialogs | 15.3 | 0.83 B |

![Hours and tokens by milestone.](https://github.com/michael-kitchin/agent-wars-godot/raw/main/doc/media/hours-and-tokens-by-milestone.png)

![Tokens by kind and by model.](https://github.com/michael-kitchin/agent-wars-godot/raw/main/doc/media/tokens-by-kind-and-model.png)

![The milestones on the calendar.](https://github.com/michael-kitchin/agent-wars-godot/raw/main/doc/media/milestone-timeline.png)

The summed and active hours are `summed_hours` and `active_hours` in [doc/data/effort-summary.csv](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/data/effort-summary.csv). The per-milestone figures are in [doc/data/effort-by-milestone.csv](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/data/effort-by-milestone.csv), the model split in [doc/data/effort-by-model.csv](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/data/effort-by-model.csv), the activity in [doc/data/effort-activity.csv](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/data/effort-activity.csv) and the method in [tools/effort_stats/README.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/tools/effort_stats/README.md). The CSVs use UTC, and the dates here are local.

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

The downloads are on the [releases page](https://github.com/michael-kitchin/agent-wars-godot/releases). Each release has one archive for each platform it covers, and `SHA256SUMS.txt`, which lists all of them. The builds are unsigned side-load builds, so Windows and macOS warn before the first launch.

I build and play on Windows. The Linux and macOS builds are less tested ([Known Limits](#known-limits)), so please [tell me](https://github.com/michael-kitchin/agent-wars-godot/issues) what you find.

### Install on Windows

1. Unzip the download anywhere and start `AgentWars.exe`.
2. Windows shows "Unknown publisher", and SmartScreen may say it protected your PC. Choose More info, then Run anyway.
3. To check the download, run `Get-FileHash -Algorithm SHA256 <the zip>` in PowerShell and compare the result with the line for the zip in `SHA256SUMS.txt`.

### Install on Linux

The Linux download is a `.tar.gz` for 64-bit x86 machines.

1. Install what the game needs. On Ubuntu 24.04 that's two libraries and a graphics driver with Vulkan support. Other distributions have packages of the same kind.

   ```sh
   sudo apt install libicu74 libfontconfig1 mesa-vulkan-drivers
   ```

2. Check the download: `sha256sum --check --ignore-missing SHA256SUMS.txt`, in the folder that holds both files.
3. Unpack it with `tar -xzf <the archive>` and start `./AgentWars.x86_64` in the new folder. The program and the host program are already executable.

### Install on macOS

The macOS download is a universal build, an app in a zip.

1. Unzip it.
2. Remove the quarantine mark from the folder with `xattr -dr com.apple.quarantine <the unpacked folder>`.
3. Open `Agent Wars.app`.

[doc/dedicated-host.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/dedicated-host.md) has the steps for its host program.

### Models and Keys

Each AI commander is led by a language model that you pay for through [OpenRouter](https://openrouter.ai). Make an account there, create a key, and type it into the commander's settings on the new-game screen, with the model you want. A side with no model or no key is played by the built-in commander, so you can play without a key.

On Windows, the first AI side's key is saved encrypted for your Windows account, and keys for other sides last until you close the game. On Linux and macOS, every key lasts until you close the game. A key is never written to the log or to a match file.

## How to Play

[doc/how-to-play.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/how-to-play.md) is the player's guide, from the new-game screen to the end of a match. The game's menu entry How to play and the Help button on the top bar open it in your browser.

## Play With Friends

Two to six sides can play one match over a network, each led by a person or by an AI commander. One player hosts, and the match runs on that player's computer. Everyone needs the same version of the game. Only the host needs a model key, and only when a model leads a side.

**To host:**

1. On the title screen, choose Host multiplayer. Pick the map and the options, and set each seat to Human, AI or Closed.
2. Press Open to players. Choose a password, keep the port at 47800 unless you need another, and confirm. The window then lists your computer's addresses on your own network.
3. Give your friends the address, the port and the password.
4. Press Start game when every Human seat has a player and each player has picked a home.

**To join:** choose Join multiplayer, type your name, the host's address and the password, take a seat, and pick a home.

**The firewall.** The first time you open the game to players, Windows may ask whether it may use the network. Allow it on private networks for a game at home. On Linux, open the TCP port in your firewall tool. Friends on the same network need nothing else.

**Over the internet.** Your router must pass the port on to your computer. Look for "port forwarding" in the router's settings, and forward TCP port 47800, or the one you chose. Then give your friends your public address, which the router's status page usually shows.

**The password.** Choose a long one that you use nowhere else, and tell it only to the people you invite. It keeps strangers out, and it tells your friends that they reached your computer. The guide's [Network Play](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/how-to-play.md#network-play) has more.

**When someone drops or leaves,** the seat is kept for them, and they can come back with Rejoin on the join screen. Meanwhile the side follows its standing orders. The host can choose other rules in the lobby, such as pausing to ask or a turn timer.

**When the host leaves,** the match ends for everyone. The game saves every turn, so the host can open it again later: choose Host multiplayer, then Load saved match, and let everyone join again. During a match, the host can also choose Load game… in the game menu, which ends the match for everyone and opens the saved match's lobby. After a finished match, New match takes the same people back to the lobby.

**A host with no player.** If you're used to a command line, you can also host with no window and no player, on a machine that stays on. Every download holds the program and a guide to it: `DEDICATED-HOST.md` beside the game, with a sample settings file, `dedicated-host.json`. The same guide is [doc/dedicated-host.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/dedicated-host.md) on GitHub.

## Reporting and Building

**Reporting a problem.** Open Settings, choose About and press Open log folder. On Windows the folder is `%APPDATA%\Godot\app_userdata\Agent Wars\logs`, and on Linux `~/.local/share/godot/app_userdata/Agent Wars/logs`. Attach `godot.log` to a GitHub issue or an email. When the problem was in an earlier run, also attach the newest older `godot*.log`, because each start begins a new `godot.log`. A person who runs the host program (`local`, `host` or `dedicated`) attaches the newest `host-*.log` from `%LOCALAPPDATA%\AgentWars\logs` on Windows or `~/.local/share/AgentWars/logs` on Linux, or the file that `--logs` names; the program prints its path at the start. The log holds no keys, and the game writes no messages to it, but a failed model call leaves the provider's error text there, so read it before you share it. The game's own lines show your home folder as `~`. It stays on your computer unless you send it.

**Saved matches.** The game writes every match to a file as it plays, in `%LOCALAPPDATA%\AgentWars\matches` on Windows and `~/.local/share/AgentWars/matches` on Linux. Open one with Continue or Load game on the title screen, with Load game… in the game menu, with Host multiplayer and Load saved match, or from a command line with `AgentWars.exe -- "load=<match file>"`. A match file holds what every side did and said, so share one only with people who may read all of it.

**Building from source.** [AGENTS.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/AGENTS.md) lists the commands, from `dotnet build` to the checks, and the setup of Godot 4.8 (mono). The release procedure is in [doc/releasing.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/releasing.md), and the owner's own steps for publishing are in [doc/release-checklist.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/release-checklist.md).

**The Electron game.** Its [README](https://github.com/michael-kitchin/agent-wars/blob/v3.10.3/README.md) and play documents at tag `v3.10.3` describe the rules and the interface that this port follows.

## Status

- **Version:** 0.1.0-preview.2, the second preview. The downloads are side-load builds (no store, signing, or notarization).
- **What's in it:** all 24 maps, solo play against models or the built-in commander, network play for two to six sides, tactical battles, unit damage, repair and ranks, all-AI matches to watch, save, load and replay, and recordings of the Electron game.
- **Rules:** the C# engine passed its parity check against the Electron game (3.10.3) ([doc/parity-gate.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/parity-gate.md)), and has since fixed the bugs it had copied from that game.
- **Checks:** the tests run on every pull request, on Windows and Linux. The three-platform release build runs on a version tag, or on demand.
- **Plan:** [doc/devleopment-plan-godot-v2.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/devleopment-plan-godot-v2.md). The Electron build (3.10.3) remains the live game.
- **Contributions:** this is mostly a personal R&D project, but feel free to report issues (responses will be best-effort) or create a PR (acceptance is up to me).
- **Security:** to report a vulnerability or other security problem, see [SECURITY.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/SECURITY.md).

### Known Limits

- **Linux and macOS:** the Linux download has run only in a container, and the macOS download hasn't been started on a Mac.
- **Network play:** friends connect to the host's address. There's no relay or matchmaking, so play over the internet needs port forwarding.
- **Electron matches:** the port replays the Electron game's recordings, and can't continue one of its matches.
- **Speed:** on the wide global view, the Production layer is a little slower than the rest of the map.

## License

Source code written for this port is under the [MIT license](LICENSE). Data terms, including the non-commercial term on the EarthEnv land cover the terrain is derived from, are described in [doc/licensing-and-data-v1.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/licensing-and-data-v1.md). The packages that ship, and the datasets behind the map packs, are listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
