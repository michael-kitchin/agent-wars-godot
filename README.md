# Agent Wars (Godot Port)

A Godot 4.7 .NET port of [Agent Wars](https://github.com/michael-kitchin/agent-wars), a turn-based grand strategy game on a real-Earth hex map where opponents are large language models. The port keeps the game's rules and AI, adds multiplayer from the ground up, and moves the client to Godot with C#.

**Status:** early build. The solution and a console program exist. The map packs and their loader, the pipelines, the hex geometry, the terrain cover rules, the match state with its opening units, the home loss, knockout and win rules, movement, standing orders, fog of war, control, production, fortifications, credits and mercenaries are ported, and the host plays them for human and AI seats on any map. Combat, air power and weather are ported too, and units fight. Cargo orders and Neutral's transports are ported too. The AI's own order rules and tactical battles are not ported. The host writes every match it hosts to a file, but cannot load one yet. The OpenRouter client is built, but no AI seat calls a model yet.

The Godot client opens on a new-game screen and plays a match: it starts a host in its own process, draws the map as raised terrain with territory, fog, unit coins, marks and a minimap from the seat's view, lets a human give every kind of order that it offers except loading and boarding, plays each resolved turn back with its dice, and can observe an all-AI match, one turn at a time or by itself. A knocked-out seat and the end of a match have their own dialogs. Scripted commanders play the AI seats, and the interface is being brought to the reference's look. The client also keeps a proof of the 3D map, which draws every map from elevation packs with sample coins, trees and a route and can open a battle on one hex. All 24 maps have elevation packs.

The Electron build (3.10.3) remains the live game.

Start with [doc/README.md](doc/README.md). The plan is [doc/devleopment-plan-godot-v2.md](doc/devleopment-plan-godot-v2.md).

## License

Source code written for this port is under the [MIT license](LICENSE). Data terms, including the non-commercial term on the EarthEnv land cover the terrain is derived from, are described in [doc/licensing-and-data-v1.md](doc/licensing-and-data-v1.md). The packages that ship, and the datasets behind the map packs, are listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
