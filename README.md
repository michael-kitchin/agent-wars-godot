# Agent Wars (Godot Port)

A Godot 4.7 .NET port of [Agent Wars](https://github.com/michael-kitchin/agent-wars), a turn-based grand strategy game on a real-Earth hex map where opponents are large language models. The port keeps the game's rules and AI, adds multiplayer from the ground up, and moves the client to Godot with C#.

**Status:** early build. The solution, a stub host loop and a console program exist. The map packs, the pipelines, the hex geometry and the terrain cover rules are ported, but no game uses them yet, and there are no other reference rules. The Electron build (3.10.3) remains the live game.

Start with [doc/README.md](doc/README.md). The plan is [doc/devleopment-plan-godot-v2.md](doc/devleopment-plan-godot-v2.md).

## License

Source code written for this port is under the [MIT license](LICENSE). Data terms, including the non-commercial term on the EarthEnv land cover the terrain is derived from, are described in [doc/licensing-and-data-v1.md](doc/licensing-and-data-v1.md). The packages that ship, and the datasets behind the map packs, are listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
