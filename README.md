# Agent Wars (Godot Port)

A Godot 4.7 .NET port of [Agent Wars](https://github.com/michael-kitchin/agent-wars), a turn-based grand strategy game on a real-Earth hex map where opponents are large language models. The port keeps the game's rules and AI, adds multiplayer from the ground up, and moves the client to Godot with C#.

**Status:** early build. The solution and a console program exist. The map packs and their loader, the pipelines, the hex geometry, the terrain cover rules, the match state with its opening units, the home loss, knockout and win rules, movement, standing orders, fog of war, control, production, fortifications, credits and mercenaries are ported, and the host plays them for human and AI seats on any map. Combat, air power and weather are ported too, and units fight. Cargo orders and Neutral's transports are ported too. The AI's prompts, tools, replies and consultation loop are ported, and a model can lead an AI seat when the console names one and the environment holds a key. No real model has been called in any test. Tactical battles, messages and agreements are not ported yet. The host writes every match it hosts to a file, but cannot load one yet.

A proof of the 3D map runs in the Godot client: it draws every map as raised terrain from elevation packs, with sample coins, trees and a route, and opens a battle on one hex. It uses made-up units and territory and no host state, and the user has accepted its look. All 24 maps have elevation packs.

The Electron build (3.10.3) remains the live game.

Start with [doc/README.md](doc/README.md). The plan is [doc/devleopment-plan-godot-v2.md](doc/devleopment-plan-godot-v2.md).

## License

Source code written for this port is under the [MIT license](LICENSE). Data terms, including the non-commercial term on the EarthEnv land cover the terrain is derived from, are described in [doc/licensing-and-data-v1.md](doc/licensing-and-data-v1.md). The packages that ship, and the datasets behind the map packs, are listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
